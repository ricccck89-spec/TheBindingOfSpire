using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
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
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class CrookedPenny : IChargeableRelic, IClickableRelic
{
	private const float BaseSuccessChance = 0.50f;
	private const float LuckChanceScale = 0.02f;
	private const float MinSuccessChance = 0.35f;
	private const float MaxSuccessChance = 0.65f;

	private AbstractRoom? _currentRoom;
	private bool _pendingAction;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	public override int DisplayAmount => _currentCharge;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("MaxRelicCopies", 2m),
		new IntVar("FailRefund", 2m)
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public CrookedPenny()
	{
		_currentCharge = 4;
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

		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		AbstractRoom? activeRoom = _currentRoom ?? Owner?.RunState?.CurrentRoom;

		if (overlayScreen is NRewardsScreen rewardsScreen)
		{
			RewardsSet? rewardsSet = AccessTools.FieldRefAccess<NRewardsScreen, RewardsSet>(rewardsScreen, "_rewardsSet");
			if (rewardsSet == null || !rewardsSet.Rewards.Any(reward => !reward.SuccessfullySelected))
			{
				return;
			}
			_pendingAction = true;
			sync.RequestEnqueue(new CrookedPennyAction(Owner, this, CrookedPennyAction.ModeRewards));
			return;
		}

		if (activeRoom is MerchantRoom)
		{
			TryEnqueueShopAction(sync);
		}
		else if (activeRoom is EventRoom { CanonicalEvent: IsaacDevilRoom or IsaacAngelRoom })
		{
			TryEnqueueDevilOrAngelAction(sync);
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		// 正常点击已由 OnGuiInput 路由至 CrookedPennyAction 保障联机同步；此处保留空实现供接口兼容。
		return Task.CompletedTask;
	}

	internal async Task ExecuteSyncedAsync(
		int mode,
		List<ModelId> relicIds,
		List<ModelId> potionIds,
		List<ModelId> cardIds,
		List<int> cardUpgrades)
	{
		try
		{
			if (!Activated)
			{
				return;
			}

			ConsumeCharge();
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_CROOKED_PENNY, 0.75f);

			bool succeeded = LuckService.EvaluateChance(
				Owner,
				Owner.PlayerRng.Rewards,
				BaseSuccessChance,
				LuckChanceScale,
				MinSuccessChance,
				MaxSuccessChance);

			switch (mode)
			{
				case CrookedPennyAction.ModeRewards:
					await ExecuteRewardsModeAsync(succeeded);
					break;
				case CrookedPennyAction.ModeShop:
					await ExecuteShopModeAsync(succeeded, relicIds);
					break;
				case CrookedPennyAction.ModeDevilOrAngelRoom:
					await ExecuteDevilOrAngelModeAsync(succeeded, relicIds);
					break;
			}
		}
		finally
		{
			_pendingAction = false;
		}
	}

	private void TryEnqueueShopAction(ActionQueueSynchronizer sync)
	{
		MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
		if (inventory == null)
		{
			return;
		}

		List<ModelId> relicIds = inventory.RelicEntries
			.Where(entry => entry.IsStocked && entry.Model != null)
			.Select(entry => entry.Model!.Id)
			.ToList();

		if (relicIds.Count == 0)
		{
			return;
		}

		_pendingAction = true;
		sync.RequestEnqueue(new CrookedPennyAction(Owner, this, CrookedPennyAction.ModeShop, relicIds));
	}

	private void TryEnqueueDevilOrAngelAction(ActionQueueSynchronizer sync)
	{
		SanctumOfferBoard? devilInventory = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
		if (devilInventory == null)
		{
			return;
		}

		List<ModelId> relicIds = devilInventory.DevilRelicEntries
			.Where(entry => entry.IsStocked && entry.Model != null)
			.Select(entry => entry.Model!.Id)
			.ToList();

		if (relicIds.Count == 0)
		{
			return;
		}

		_pendingAction = true;
		sync.RequestEnqueue(new CrookedPennyAction(Owner, this, CrookedPennyAction.ModeDevilOrAngelRoom, relicIds));
	}

	private async Task ExecuteRewardsModeAsync(bool succeeded)
	{
		if (succeeded)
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
			return;
		}

		RewardSyncHelper.MarkAllPendingRewardsConsumed(Owner);
		if (LocalContext.IsMe(Owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen clearScreen)
		{
			ClearRewardsScreenUi(clearScreen);
		}
		await HandleTailsFallbackAsync();
	}

	private async Task ExecuteShopModeAsync(bool succeeded, List<ModelId> relicIds)
	{
		if (succeeded)
		{
			await GrantCappedRelicCopiesAsync(relicIds);
			return;
		}

		if (LocalContext.IsMe(Owner))
		{
			MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
			if (inventory != null)
			{
				ClearMerchantEntries(inventory);
			}
		}
		await HandleTailsFallbackAsync();
	}

	private async Task ExecuteDevilOrAngelModeAsync(bool succeeded, List<ModelId> relicIds)
	{
		if (succeeded)
		{
			await GrantCappedRelicCopiesAsync(relicIds);
			return;
		}

		if (LocalContext.IsMe(Owner))
		{
			SanctumOfferBoard? devilInventory = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			if (devilInventory != null)
			{
				ClearDevilEntries(devilInventory);
			}
		}
		await HandleTailsFallbackAsync();
	}

	private async Task GrantCappedRelicCopiesAsync(List<ModelId> relicIds)
	{
		if (relicIds.Count == 0)
		{
			return;
		}

		int maxCopies = DynamicVars["MaxRelicCopies"].IntValue;
		List<ModelId> pool = new(relicIds);
		List<ModelId> selected = pool
			.UnstableShuffle(Owner.PlayerRng.Rewards)
			.Take(maxCopies)
			.ToList();

		foreach (ModelId relicId in selected)
		{
			RelicModel? canonical = ModelDb.GetByIdOrNull<RelicModel>(relicId);
			if (canonical != null)
			{
				await RelicCmd.Obtain(canonical.ToMutable(), Owner);
			}
		}
	}

	private async Task HandleTailsFallbackAsync()
	{
		IncreaseCharge(DynamicVars["FailRefund"].IntValue);
		await PlayerCmd.GainGold(1m, Owner);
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

	private static void ClearRewardsScreenUi(NRewardsScreen screen)
	{
		List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(screen, "_rewardButtons");
		Control container = AccessTools.FieldRefAccess<NRewardsScreen, Control>(screen, "_rewardsContainer");

		foreach (Control button in rewardButtons.ToList())
		{
			container.RemoveChild(button);
			button.QueueFree();
		}

		rewardButtons.Clear();
		AccessTools.Method(typeof(NRewardsScreen), "UpdateScreenState")?.Invoke(screen, null);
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

	private static void ClearMerchantEntries(MerchantInventory inventory)
	{
		foreach (MerchantEntry entry in inventory.AllEntries.ToList())
		{
			AccessTools.Method(entry.GetType(), "ClearAfterPurchase")?.Invoke(entry, null);
			entry.OnMerchantInventoryUpdated();
		}
	}

	private static void ClearDevilEntries(SanctumOfferBoard inventory)
	{
		foreach (PactRelicOffer entry in inventory.DevilRelicEntries.ToList())
		{
			AccessTools.Method(typeof(PactRelicOffer), "ClearAfterPurchase")?.Invoke(entry, null);
			entry.OnMerchantInventoryUpdated();
		}
	}
}
