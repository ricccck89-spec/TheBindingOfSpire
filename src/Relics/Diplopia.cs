using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Diplopia : RelicModel, IClickableRelic
{
	private AbstractRoom? _currentRoom;
	private bool _wasUsed;
	private bool _pendingAction;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => !_wasUsed;

	public override bool IsUsedUp => _wasUsed;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxRelicCopies", 2m),
		new IntVar("MaxPotionCopies", 1m),
		new IntVar("DeckCopies", 2m)
	];

	[SavedProperty]
	public bool WasUsed
	{
		get => _wasUsed;
		set
		{
			AssertMutable();
			_wasUsed = value;
			if (IsUsedUp)
			{
				Status = RelicStatus.Disabled;
			}
		}
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		_currentRoom = room;
		_pendingAction = false;
		return Task.CompletedTask;
	}

	public void OnGuiInput(InputEvent inputEvent)
	{
		if (!IsMutable || Owner == null || !LocalContext.IsMe(Owner))
		{
			return;
		}

		if (inputEvent is not InputEventMouseButton mouseButton || !mouseButton.Pressed || !Activated || mouseButton.ButtonIndex != MouseButton.Right)
		{
			return;
		}

		ActionQueueSynchronizer? sync = RunManager.Instance?.ActionQueueSynchronizer;
		if (sync == null || sync.CombatState != ActionSynchronizerCombatState.NotInCombat || _pendingAction)
		{
			return;
		}

		if (!TryBuildLocalAction(out DiplopiaAction? action) || action == null)
		{
			return;
		}

		_pendingAction = true;
		sync.RequestEnqueue(action);
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		// 正常点击已由 OnGuiInput 路由至 DiplopiaAction 保障联机同步；
		// 此处仅用于程序化回放（如 ?Card）时的兜底直接结算。
		if (!eventMouseButton.Pressed || _wasUsed)
		{
			return;
		}

		if (TryDetectLocalPayload(out int mode, out List<ModelId> relicIds, out List<ModelId> potionIds, out RelicRarity treasureRarity))
		{
			await ExecuteSyncedAsync(playerChoiceContext, mode, relicIds, potionIds, treasureRarity);
		}
	}

	internal async Task ExecuteSyncedAsync(
		PlayerChoiceContext choiceContext,
		int mode,
		List<ModelId> relicIds,
		List<ModelId> potionIds,
		RelicRarity treasureRarity)
	{
		try
		{
			if (_wasUsed)
			{
				return;
			}

			WasUsed = true;
			Status = RelicStatus.Disabled;
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DIPLOPIA, 0.75f);

			switch (mode)
			{
				case DiplopiaAction.ModeRewards:
					ExecuteRewardsMode();
					break;

				case DiplopiaAction.ModeShop:
					await ExecuteShopModeAsync(relicIds, potionIds);
					break;

				case DiplopiaAction.ModeDevilOrAngelRoom:
					await GrantCappedRelicsAsync(relicIds, DynamicVars["MaxRelicCopies"].IntValue);
					break;

				case DiplopiaAction.ModeTreasureRoom:
					await ExecuteTreasureModeAsync(treasureRarity);
					break;

				case DiplopiaAction.ModeDeckCopy:
					await ExecuteDeckCopyModeAsync(choiceContext);
					break;
			}
		}
		finally
		{
			_pendingAction = false;
		}
	}

	private bool TryBuildLocalAction(out DiplopiaAction? action)
	{
		action = null;
		if (!TryDetectLocalPayload(out int mode, out List<ModelId> relicIds, out List<ModelId> potionIds, out RelicRarity treasureRarity))
		{
			return false;
		}

		action = new DiplopiaAction(Owner, this, mode, relicIds, potionIds, (int)treasureRarity);
		return true;
	}

	private bool TryDetectLocalPayload(
		out int mode,
		out List<ModelId> relicIds,
		out List<ModelId> potionIds,
		out RelicRarity treasureRarity)
	{
		mode = -1;
		relicIds = new List<ModelId>();
		potionIds = new List<ModelId>();
		treasureRarity = RelicRarity.None;

		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		if (overlayScreen is NRewardsScreen rewardsScreen)
		{
			RewardsSet? rewardsSet = AccessTools.FieldRefAccess<NRewardsScreen, RewardsSet>(rewardsScreen, "_rewardsSet");
			if (rewardsSet != null && rewardsSet.Rewards.Any(reward => !reward.SuccessfullySelected))
			{
				mode = DiplopiaAction.ModeRewards;
				return true;
			}
		}

		AbstractRoom? activeRoom = _currentRoom ?? Owner?.RunState?.CurrentRoom;
		if (activeRoom is MerchantRoom)
		{
			MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
			if (inventory != null)
			{
				relicIds = inventory.RelicEntries
					.Where(entry => entry.IsStocked && entry.Model != null)
					.Select(entry => entry.Model!.Id)
					.ToList();
				potionIds = inventory.PotionEntries
					.Where(entry => entry.IsStocked && entry.Model != null)
					.Select(entry => entry.Model!.Id)
					.ToList();

				if (relicIds.Count > 0 || potionIds.Count > 0)
				{
					mode = DiplopiaAction.ModeShop;
					return true;
				}
			}
		}
		else if (activeRoom is EventRoom { CanonicalEvent: IsaacDevilRoom or IsaacAngelRoom })
		{
			SanctumOfferBoard? sanctumBoard = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			if (sanctumBoard != null)
			{
				relicIds = sanctumBoard.DevilRelicEntries
					.Where(entry => entry.IsStocked && entry.Model != null)
					.Select(entry => entry.Model!.Id)
					.ToList();
				if (relicIds.Count > 0)
				{
					mode = DiplopiaAction.ModeDevilOrAngelRoom;
					return true;
				}
			}
		}
		else if (activeRoom is TreasureRoom)
		{
			IReadOnlyList<RelicModel>? treasureRelics = RunManager.Instance?.TreasureRoomRelicSynchronizer?.CurrentRelics;
			if (treasureRelics is { Count: > 0 })
			{
				treasureRarity = treasureRelics[0].Rarity;
				mode = DiplopiaAction.ModeTreasureRoom;
				return true;
			}
		}

		if (Owner?.Deck?.Cards != null && Owner.Deck.Cards.Count > 0)
		{
			mode = DiplopiaAction.ModeDeckCopy;
			return true;
		}

		return false;
	}

	private void ExecuteRewardsMode()
	{
		List<Reward>? syncedCopies = DuplicateSyncedRewardsSet();
		if (LocalContext.IsMe(Owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			if (syncedCopies != null)
			{
				AddRewardButtons(rewardsScreen, syncedCopies);
			}
			else
			{
				DuplicateLocalRewardsScreen(rewardsScreen);
			}
		}
	}

	private async Task ExecuteShopModeAsync(List<ModelId> relicIds, List<ModelId> potionIds)
	{
		await GrantCappedRelicsAsync(relicIds, DynamicVars["MaxRelicCopies"].IntValue);

		if (potionIds.Count > 0)
		{
			int maxPotions = DynamicVars["MaxPotionCopies"].IntValue;
			List<ModelId> chosenPotions = new List<ModelId>(potionIds)
				.UnstableShuffle(Owner.PlayerRng.Rewards)
				.Take(maxPotions)
				.ToList();

			foreach (ModelId potionId in chosenPotions)
			{
				PotionModel? canonical = ModelDb.GetByIdOrNull<PotionModel>(potionId);
				if (canonical != null)
				{
					await PotionCmd.TryToProcure(canonical.ToMutable(), Owner);
				}
			}
		}
	}

	private async Task GrantCappedRelicsAsync(List<ModelId> relicIds, int maxCount)
	{
		if (relicIds.Count == 0 || maxCount <= 0)
		{
			return;
		}

		List<ModelId> chosenRelics = new List<ModelId>(relicIds)
			.UnstableShuffle(Owner.PlayerRng.Rewards)
			.Take(maxCount)
			.ToList();

		foreach (ModelId relicId in chosenRelics)
		{
			RelicModel? canonical = ModelDb.GetByIdOrNull<RelicModel>(relicId);
			if (canonical != null)
			{
				await RelicCmd.Obtain(canonical.ToMutable(), Owner);
			}
		}
	}

	private async Task ExecuteTreasureModeAsync(RelicRarity treasureRarity)
	{
		RelicRarity rarity = treasureRarity is RelicRarity.None or RelicRarity.Starter
			? RelicFactory.RollRarity(Owner.PlayerRng.Rewards)
			: treasureRarity;

		RelicModel extraRelic = RelicFactory.PullNextRelicFromFront(Owner, rarity);
		if (!extraRelic.IsMutable)
		{
			extraRelic = extraRelic.ToMutable();
		}
		await RelicCmd.Obtain(extraRelic, Owner);
	}

	private async Task ExecuteDeckCopyModeAsync(PlayerChoiceContext choiceContext)
	{
		List<CardModel> deckCards = Owner.Deck.Cards.ToList();
		if (deckCards.Count == 0)
		{
			return;
		}

		int pickCount = Math.Min(DynamicVars["DeckCopies"].IntValue, deckCards.Count);
		CardSelectorPrefs prefs = new(new LocString("relics", "DIPLOPIA.selectionScreenPrompt"), pickCount);
		IEnumerable<CardModel> selected = await CardSelectCmd.FromSimpleGrid(
			context: choiceContext,
			cardsIn: deckCards,
			player: Owner,
			prefs: prefs);

		foreach (CardModel original in selected)
		{
			CardModel clone = Owner.RunState.CreateCard(original.CanonicalInstance, Owner);
			for (int u = 0; u < original.CurrentUpgradeLevel; u++)
			{
				if (clone.IsUpgradable)
				{
					CardCmd.Upgrade(clone);
				}
			}
			CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(clone, PileType.Deck));
		}
	}

	private List<Reward>? DuplicateSyncedRewardsSet()
	{
		if (!RewardSyncHelper.TryGetTopRewardsSet(Owner, out RewardsSet? rewardsSet, out _) || rewardsSet == null)
		{
			return null;
		}

		return AppendPendingCopies(rewardsSet);
	}

	private void DuplicateLocalRewardsScreen(NRewardsScreen screen)
	{
		RewardsSet rewardsSet = AccessTools.FieldRefAccess<NRewardsScreen, RewardsSet>(screen, "_rewardsSet");
		List<Reward> copies = AppendPendingCopies(rewardsSet);
		AddRewardButtons(screen, copies);
	}

	private List<Reward> AppendPendingCopies(RewardsSet rewardsSet)
	{
		List<Reward> pending = rewardsSet.Rewards.Where(reward => !reward.SuccessfullySelected).ToList();
		List<Reward> copies = [];

		foreach (Reward reward in pending)
		{
			Reward? copy = CloneReward(reward);
			if (copy != null)
			{
				rewardsSet.Rewards.Add(copy);
				copies.Add(copy);
			}
		}

		return copies;
	}

	private Reward? CloneReward(Reward reward)
	{
		switch (reward)
		{
			case RelicReward { Relic: not null } relicReward:
				return new RelicReward((RelicModel)relicReward.Relic.ClonePreservingMutability(), Owner);

			case PotionReward { Potion: not null } potionReward:
				return new PotionReward((PotionModel)potionReward.Potion.ClonePreservingMutability(), Owner);

			case GoldReward goldReward:
				return new GoldReward(goldReward.Amount, Owner);

			case CardReward cardReward:
			{
				CardCreationOptions options = cardReward.Options;
				CardCreationOptions rerollOptions = cardReward.RerollOptions;
				List<CardModel> clonedCards = cardReward.Cards
					.Select(card => (CardModel)card.ClonePreservingMutability())
					.ToList();
				return new CardReward(clonedCards, options.Source, Owner, rerollOptions);
			}

			default:
				return null;
		}
	}

	private static void AddRewardButtons(NRewardsScreen screen, List<Reward> rewards)
	{
		List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(screen, "_rewardButtons");
		Control container = AccessTools.FieldRefAccess<NRewardsScreen, Control>(screen, "_rewardsContainer");

		foreach (Reward reward in rewards)
		{
			Control buttonControl;
			if (reward is LinkedRewardSet linkedReward)
			{
				buttonControl = NLinkedRewardSet.Create(linkedReward, screen);
				buttonControl.Connect(NLinkedRewardSet.SignalName.RewardClaimed, Callable.From<NLinkedRewardSet>(screen.RewardCollectedFrom));
			}
			else
			{
				buttonControl = NRewardButton.Create(reward, screen);
				buttonControl.Connect(NRewardButton.SignalName.RewardClaimed, Callable.From<NRewardButton>(screen.RewardCollectedFrom));
				buttonControl.Connect(NRewardButton.SignalName.RewardSkipped, Callable.From<NRewardButton>(screen.RewardSkippedFrom));
			}

			reward.MarkContentAsSeen();
			rewardButtons.Add(buttonControl);
			container.AddChildSafely(buttonControl);
		}

		AccessTools.Method(typeof(NRewardsScreen), "UpdateScreenState")?.Invoke(screen, null);
	}
}
