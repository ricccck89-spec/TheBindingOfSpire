using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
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
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public sealed class D6 : IChargeableRelic, IClickableRelic
{
	private AbstractRoom? _currentRoom;
	private bool _pendingAction;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public TargetType TargetType => TargetType.Self;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("CardRefund", 2m)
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

	public D6()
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

		if (NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			int relicRewardCount = rewardButtons.Count(button => button is NRewardButton { Reward: RelicReward r } && !r.SuccessfullySelected);
			if (relicRewardCount > 0)
			{
				_pendingAction = true;
				sync.RequestEnqueue(new D6RerollAction(Owner, this, D6RerollAction.ModeRewards, relicRewardCount));
				return;
			}

			int cardRewardCount = rewardButtons.Count(button => button is NRewardButton { Reward: CardReward cr } && !cr.SuccessfullySelected);
			if (cardRewardCount > 0)
			{
				_pendingAction = true;
				sync.RequestEnqueue(new D6RerollAction(Owner, this, D6RerollAction.ModeCardRewards, cardRewardCount));
				return;
			}
		}

		AbstractRoom? activeRoom = _currentRoom ?? Owner?.RunState?.CurrentRoom;
		switch (activeRoom)
		{
			case MerchantRoom:
			{
				IReadOnlyList<MerchantRelicEntry>? relicEntries = NMerchantRoom.Instance?.Inventory?.Inventory?.RelicEntries;
				if (relicEntries != null && relicEntries.Any(entry => entry.IsStocked && entry.Model != null))
				{
					_pendingAction = true;
					sync.RequestEnqueue(new D6RerollAction(Owner, this, D6RerollAction.ModeShop));
				}
				break;
			}

			case EventRoom { CanonicalEvent: IsaacDevilRoom or IsaacAngelRoom } eventRoom:
			{
				IReadOnlyList<PactRelicOffer>? entries = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard?.DevilRelicEntries;
				if (entries != null && entries.Any(entry => entry.IsStocked))
				{
					int mode = eventRoom.CanonicalEvent is IsaacAngelRoom
						? D6RerollAction.ModeAngelRoom
						: D6RerollAction.ModeDevilRoom;
					_pendingAction = true;
					sync.RequestEnqueue(new D6RerollAction(Owner, this, mode));
				}
				break;
			}

			case TreasureRoom:
			{
				IReadOnlyList<RelicModel>? treasureRelics = RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics;
				if (treasureRelics is { Count: > 0 })
				{
					_pendingAction = true;
					sync.RequestEnqueue(new D6RerollAction(Owner, this, D6RerollAction.ModeTreasureRoom));
				}
				break;
			}
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		// 正常点击已由 OnGuiInput 路由至 D6RerollAction 保障联机同步；此处保留空实现供接口兼容。
		return Task.CompletedTask;
	}

	internal Task ExecuteSyncedRerollAsync(int mode, int rewardRelicCount)
	{
		try
		{
			if (!Activated)
			{
				return Task.CompletedTask;
			}

			Log.Info($"D6 triggered (mode={mode}).");

			if ((mode == D6RerollAction.ModeRewards || mode == D6RerollAction.ModeCardRewards) && rewardRelicCount <= 0)
			{
				return Task.CompletedTask;
			}

			if (mode == D6RerollAction.ModeTreasureRoom
				&& RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics is not { Count: > 0 })
			{
				return Task.CompletedTask;
			}

			if (mode == D6RerollAction.ModeCardRewards)
			{
				ConsumeCharge();
				Flash();
				bool rerolled = RelicRerollHelper.ExecuteRerollByMode(
					Owner,
					mode,
					rewardRelicCount,
					"D6",
					preserveMinRarity: false,
					rollLuckySixUpgrade: false);
				if (rerolled)
				{
					IncreaseCharge(DynamicVars["CardRefund"].IntValue);
				}
				return Task.CompletedTask;
			}

			if (mode is D6RerollAction.ModeRewards
				or D6RerollAction.ModeShop
				or D6RerollAction.ModeDevilRoom
				or D6RerollAction.ModeAngelRoom
				or D6RerollAction.ModeTreasureRoom)
			{
				ConsumeCharge();
				Flash();
				RelicRerollHelper.ExecuteRerollByMode(
					Owner,
					mode,
					rewardRelicCount,
					"D6",
					preserveMinRarity: true,
					rollLuckySixUpgrade: true);
			}

			return Task.CompletedTask;
		}
		finally
		{
			_pendingAction = false;
		}
	}
}
