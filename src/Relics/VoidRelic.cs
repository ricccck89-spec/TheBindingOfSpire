using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// 虚空（Void，以撒 ID 477）：
/// 4 充能主动遗物（战斗内/外均可使用，完整支持多人联机同步）。
/// - 战斗外右键：通过 VoidConsumeAction 广播持有者本地扫描到的奖励/商店/恶魔房（及单人宝箱房）遗物，
///   仅在持有者本地清理界面，全队同步结算属性强化与主动吸收。
/// - 战斗内右键：全队同步发动所有已吸收的战斗/通用主动遗物效果。
/// </summary>
public class VoidRelic : IChargeableRelic, IClickableRelic
{
	private static readonly HashSet<Type> SingleUseActiveTypes = new HashSet<Type>
	{
		typeof(KeepersGift),
		typeof(AlabasterBox)
	};

	// 自毁/递归或强依赖本地房间 UI 的主动遗物，吞噬时直接按被动遗物转化为 2 项永久属性（保证联机安全）
	private static readonly HashSet<Type> TreatAsPassiveActiveTypes = new HashSet<Type>
	{
		typeof(VoidRelic),
		typeof(RKey),
		typeof(Mercurius),
		typeof(BloodOath),
		typeof(D4),
		typeof(SharpPlug),
		typeof(D6),
		typeof(CrookedPenny),
		typeof(Diplopia),
		typeof(Teleport)
	};

	private AbstractRoom? _currentRoom;
	private bool _pendingOutOfCombatAction;
	private List<int>? _pendingShopSlotIndices;
	private List<int>? _pendingDevilSlotIndices;
	private int _bonusStrength;
	private int _bonusDexterity;
	private int _bonusMaxHp;
	private int _bonusSoulHeart;
	private int _bonusBlock;
	private readonly List<ModelId> _absorbedActives = new List<ModelId>();

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(4m),
		new IntVar("VoidStr", 0m),
		new IntVar("VoidDex", 0m),
		new IntVar("VoidMaxHp", 0m),
		new IntVar("VoidSoulHeart", 0m),
		new IntVar("VoidBlock", 0m),
		new IntVar("VoidActives", 0m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			List<IHoverTip> tips = new List<IHoverTip>();
			HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
			foreach (ModelId id in _absorbedActives)
			{
				if (!seen.Add(id.ToString()))
				{
					continue;
				}
				try
				{
					RelicModel? model = ModelDb.GetByIdOrNull<RelicModel>(id);
					if (model != null)
					{
						tips.AddRange(HoverTipFactory.FromRelic(model));
					}
				}
				catch
				{
				}
			}
			return tips;
		}
	}

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public string VoidStatsData
	{
		get => $"{_bonusStrength},{_bonusDexterity},{_bonusMaxHp},{_bonusSoulHeart},{_bonusBlock}";
		set
		{
			AssertMutable();
			_bonusStrength = 0;
			_bonusDexterity = 0;
			_bonusMaxHp = 0;
			_bonusSoulHeart = 0;
			_bonusBlock = 0;
			if (!string.IsNullOrWhiteSpace(value))
			{
				string[] parts = value.Split(',');
				if (parts.Length >= 1 && int.TryParse(parts[0], out int s)) _bonusStrength = Math.Max(0, s);
				if (parts.Length >= 2 && int.TryParse(parts[1], out int d)) _bonusDexterity = Math.Max(0, d);
				if (parts.Length >= 3 && int.TryParse(parts[2], out int m)) _bonusMaxHp = Math.Max(0, m);
				if (parts.Length >= 4 && int.TryParse(parts[3], out int sh)) _bonusSoulHeart = Math.Max(0, sh);
				if (parts.Length >= 5 && int.TryParse(parts[4], out int b)) _bonusBlock = Math.Max(0, b);
			}
			SyncDynamicVars();
		}
	}

	[SavedProperty]
	public string AbsorbedActivesData
	{
		get => _absorbedActives.Count == 0
			? string.Empty
			: string.Join(";", _absorbedActives.Select((ModelId id) => id.ToString()));
		set
		{
			AssertMutable();
			_absorbedActives.Clear();
			if (!string.IsNullOrWhiteSpace(value))
			{
				foreach (string token in value.Split(';', StringSplitOptions.RemoveEmptyEntries))
				{
					try
					{
						ModelId id = ModelId.Deserialize(token);
						if (ModelDb.GetByIdOrNull<RelicModel>(id) != null)
						{
							_absorbedActives.Add(id);
						}
					}
					catch (Exception ex)
					{
						Log.Warn($"[IsaacPlugin] VoidRelic failed to deserialize absorbed active '{token}': {ex.Message}");
					}
				}
			}
			SyncDynamicVars();
		}
	}

	public VoidRelic()
	{
		_currentCharge = 4;
	}

	private void SyncDynamicVars()
	{
		try
		{
			base.DynamicVars["VoidStr"].BaseValue = _bonusStrength;
			base.DynamicVars["VoidDex"].BaseValue = _bonusDexterity;
			base.DynamicVars["VoidMaxHp"].BaseValue = _bonusMaxHp;
			base.DynamicVars["VoidSoulHeart"].BaseValue = _bonusSoulHeart;
			base.DynamicVars["VoidBlock"].BaseValue = _bonusBlock;
			base.DynamicVars["VoidActives"].BaseValue = _absorbedActives.Count;
		}
		catch
		{
		}
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		_currentRoom = room;
		_pendingOutOfCombatAction = false;
		_pendingShopSlotIndices = null;
		_pendingDevilSlotIndices = null;
		VoidSelectPopup.CloseActive();
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		if (_bonusStrength <= 0 && _bonusDexterity <= 0 && _bonusBlock <= 0)
		{
			return;
		}

		Flash(new Creature[] { base.Owner.Creature });
		if (_bonusStrength > 0)
		{
			await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, _bonusStrength, base.Owner.Creature, null);
		}
		if (_bonusDexterity > 0)
		{
			await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, _bonusDexterity, base.Owner.Creature, null);
		}
		if (_bonusBlock > 0)
		{
			await CreatureCmd.GainBlock(base.Owner.Creature, _bonusBlock, ValueProp.Unpowered, null);
		}
	}

	/// <summary>
	/// 自定义输入路由：战斗内走 ActivateRelicCmdAction；战斗外仅在本地扫描可吞噬遗物并通过 VoidConsumeAction 广播，
	/// 避免联机时队友端误读队友自己的奖励/商店/恶魔房造成不同步。
	/// </summary>
	public void OnGuiInput(InputEvent inputEvent)
	{
		if (!base.IsMutable || base.Owner == null || !LocalContext.IsMe(base.Owner))
		{
			return;
		}
		if (inputEvent is not InputEventMouseButton mouseBtn || !mouseBtn.Pressed || !Activated || mouseBtn.ButtonIndex != MouseButton.Right)
		{
			return;
		}

		ActionQueueSynchronizer? sync = RunManager.Instance?.ActionQueueSynchronizer;
		if (sync == null)
		{
			return;
		}

		ActionSynchronizerCombatState combatState = sync.CombatState;
		if (combatState != ActionSynchronizerCombatState.NotInCombat && combatState != ActionSynchronizerCombatState.PlayPhase)
		{
			return;
		}

		if (combatState == ActionSynchronizerCombatState.PlayPhase)
		{
			sync.RequestEnqueue(new ActivateRelicCmdAction(this, GameActionType.CombatPlayPhaseOnly, inputEvent, null));
			return;
		}

		// 战斗外路径（仅在点击者本地执行扫描与余额校验，再将结果打包进 VoidConsumeAction 广播给全队）
		if (_pendingOutOfCombatAction || VoidSelectPopup.IsOpen)
		{
			return;
		}

		// 若当前在商店或恶魔房且没有奖励弹窗遮挡，弹出单选界面让玩家挑选 1 件吞噬（防止一次把钱/血花光）
		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		AbstractRoom? room = _currentRoom ?? base.Owner?.RunState?.CurrentRoom;
		if (overlayScreen is not NRewardsScreen && (room is MerchantRoom || (room is EventRoom evRoom && evRoom.CanonicalEvent is IsaacDevilRoom)))
		{
			bool isDevilRoom = room is EventRoom;
			List<VoidSelectPopup.OptionItem> options = BuildPaidRoomOptions(isDevilRoom);
			bool anyAffordable = options.Any((VoidSelectPopup.OptionItem o) => o.CanAfford);
			if (anyAffordable)
			{
				VoidSelectPopup.Show(
					isDevilRoom,
					options,
					onSelected: (VoidSelectPopup.OptionItem picked) =>
					{
						if (_pendingOutOfCombatAction || !Activated)
						{
							return;
						}
						_pendingOutOfCombatAction = true;
						_pendingShopSlotIndices = isDevilRoom ? null : new List<int> { picked.SlotIndex };
						_pendingDevilSlotIndices = isDevilRoom ? new List<int> { picked.SlotIndex } : null;
						List<ModelId> pickedIds = new List<ModelId> { picked.Relic.Id };
						int gCost = isDevilRoom ? 0 : picked.Cost;
						int hpCost = isDevilRoom ? picked.Cost : 0;
						sync.RequestEnqueue(new VoidConsumeAction(base.Owner, this, pickedIds, gCost, hpCost, isDevilRoom));
					});
				return;
			}

			// 买不起任何商店/恶魔房遗物时：若已吸收战斗外主动则照常发动，否则播失败音效不耗充能
			List<ModelId> fallbackActives = GetTriggerableActives(inCombat: false);
			if (fallbackActives.Count == 0)
			{
				EmbeddedAssetHelper.PlayEmbeddedWav("void_fail.wav", linearVolume: 0.7f);
				return;
			}
			_pendingOutOfCombatAction = true;
			_pendingShopSlotIndices = null;
			_pendingDevilSlotIndices = null;
			sync.RequestEnqueue(new VoidConsumeAction(base.Owner, this, new List<ModelId>(), 0, 0, false));
			return;
		}

		(List<ModelId> scannedIds, int goldCost, int maxHpCost, bool isDevilDeal, List<int>? shopSlots, List<int>? devilSlots) =
			PeekLocalOutOfCombatConsumePlan();
		List<ModelId> outOfCombatActives = GetTriggerableActives(inCombat: false);
		if (scannedIds.Count == 0 && outOfCombatActives.Count == 0)
		{
			EmbeddedAssetHelper.PlayEmbeddedWav("void_fail.wav", linearVolume: 0.7f);
			return;
		}

		_pendingOutOfCombatAction = true;
		_pendingShopSlotIndices = shopSlots;
		_pendingDevilSlotIndices = devilSlots;
		sync.RequestEnqueue(new VoidConsumeAction(base.Owner, this, scannedIds, goldCost, maxHpCost, isDevilDeal));
	}

	private List<VoidSelectPopup.OptionItem> BuildPaidRoomOptions(bool isDevilRoom)
	{
		List<VoidSelectPopup.OptionItem> options = new List<VoidSelectPopup.OptionItem>();
		if (!isDevilRoom)
		{
			MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
			int gold = base.Owner?.Gold ?? 0;
			if (inventory != null)
			{
				for (int i = 0; i < inventory.RelicEntries.Count; i++)
				{
					MerchantRelicEntry entry = inventory.RelicEntries[i];
					if (entry.IsStocked && entry.Model != null)
					{
						options.Add(new VoidSelectPopup.OptionItem
						{
							SlotIndex = i,
							Relic = entry.Model,
							Cost = entry.Cost,
							CanAfford = entry.Cost <= gold
						});
					}
				}
			}
		}
		else
		{
			SanctumOfferBoard? devilInv = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			int maxHp = base.Owner?.Creature?.MaxHp ?? 0;
			if (devilInv != null)
			{
				for (int i = 0; i < devilInv.DevilRelicEntries.Count; i++)
				{
					PactRelicOffer entry = devilInv.DevilRelicEntries[i];
					if (entry.IsStocked && entry.Model != null)
					{
						options.Add(new VoidSelectPopup.OptionItem
						{
							SlotIndex = i,
							Relic = entry.Model,
							Cost = entry.Cost,
							CanAfford = entry.Cost < maxHp
						});
					}
				}
			}
		}
		return options;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	/// <summary>
	/// 战斗内触发路径（经由 ActivateRelicCmdAction 在全队所有客户端确定性同步执行）。
	/// </summary>
	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || (decimal)_currentCharge < base.DynamicVars["Charge"].BaseValue)
		{
			return;
		}

		bool inCombat = CombatManager.Instance?.IsInProgress == true
			&& RunManager.Instance?.ActionQueueSynchronizer?.CombatState != ActionSynchronizerCombatState.NotInCombat;
		if (!inCombat)
		{
			return;
		}

		List<ModelId> toTrigger = GetTriggerableActives(inCombat: true);
		if (toTrigger.Count == 0)
		{
			if (LocalContext.IsMe(base.Owner))
			{
				EmbeddedAssetHelper.PlayEmbeddedWav("void_fail.wav", linearVolume: 0.7f);
			}
			return;
		}

		ConsumeCharge();
		EmbeddedAssetHelper.PlayEmbeddedWav("void_success.wav", linearVolume: 0.75f);
		await TriggerAbsorbedActivesAsync(toTrigger, inCombat: true, playerChoiceContext, eventMouseButton);
		SyncDynamicVars();
	}

	/// <summary>
	/// 战斗外联机同步执行入口（经由 VoidConsumeAction 在全队所有客户端同步执行）。
	/// </summary>
	internal async Task ExecuteSyncedOutOfCombatConsumeAsync(
		PlayerChoiceContext choiceContext,
		List<ModelId> consumedRelicIds,
		int goldCost,
		int maxHpCost,
		bool isDevilDeal)
	{
		try
		{
			if ((decimal)_currentCharge < base.DynamicVars["Charge"].BaseValue)
			{
				return;
			}

			List<ModelId> existingOutOfCombatActives = GetTriggerableActives(inCombat: false);
			if (consumedRelicIds.Count == 0 && existingOutOfCombatActives.Count == 0)
			{
				return;
			}

			// 全队同步标记奖励界面中被吞噬的遗物为已消耗（绝不从 RewardsSet.Rewards 移除元素，防止后续奖励 IndexOf 偏移导致联机 Choice ID 失步）
			HashSet<Reward>? markedRewards = null;
			if (consumedRelicIds.Count > 0 && goldCost == 0 && maxHpCost == 0 && !isDevilDeal)
			{
				markedRewards = RewardSyncHelper.MarkMatchingRelicRewardsConsumed(base.Owner, consumedRelicIds);
			}

			// 仅在持有者本地清理自己屏幕上本次实际吞噬的遗物 UI 槽位，绝不碰队友界面
			if (LocalContext.IsMe(base.Owner) && consumedRelicIds.Count > 0)
			{
				RemoveLocalOutOfCombatRelicsUi(_pendingShopSlotIndices, _pendingDevilSlotIndices, markedRewards);
			}

			ConsumeCharge();

			// 先扣除商店金币或恶魔房最大生命，再结算吞噬带来的永久强化
			if (goldCost > 0)
			{
				int actualGoldLoss = Math.Min(goldCost, base.Owner.Gold);
				if (actualGoldLoss > 0)
				{
					await PlayerCmd.LoseGold(actualGoldLoss, base.Owner);
				}
			}
			if (maxHpCost > 0)
			{
				int targetMaxHp = Math.Max(1, base.Owner.Creature.MaxHp - maxHpCost);
				await CreatureCmd.SetMaxHp(base.Owner.Creature, targetMaxHp);
			}
			if (isDevilDeal)
			{
				IsaacPlugin.modSave.DealWithDevil[base.Owner.NetId] = true;
				IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
				IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
				IsaacPlugin.BroadcastRunStateIfHost();
				NTopBarDevilAngelPatch.Refresh();
			}

			if (consumedRelicIds.Count > 0)
			{
				RelicPresentationHelper.PlayEmbeddedSfx("void_consumed.wav", volume: 0.78f);

				foreach (ModelId id in consumedRelicIds)
				{
					RelicModel? canonical = ModelDb.GetByIdOrNull<RelicModel>(id);
					if (canonical != null && IsAbsorbableActive(canonical))
					{
						_absorbedActives.Add(id);
						Log.Info($"[IsaacPlugin] VoidRelic absorbed active relic: {id}");
					}
					else
					{
						await GrantRandomPassiveStatsAsync();
						Log.Info($"[IsaacPlugin] VoidRelic consumed passive relic: {id}");
					}
				}
			}
			else
			{
				RelicPresentationHelper.PlayEmbeddedSfx("void_success.wav", volume: 0.75f);
			}

			if (LocalContext.IsMe(base.Owner))
			{
				SanctumOfferBoard? devilInv = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
				if (devilInv != null)
				{
					foreach (PactRelicOffer entry in devilInv.DevilRelicEntries)
					{
						entry.OnMerchantInventoryUpdated();
					}
				}
			}

			// 全队同步触发此前已吸收且适用于战斗外的主动遗物
			if (existingOutOfCombatActives.Count > 0)
			{
				InputEventMouseButton syntheticBtn = new InputEventMouseButton
				{
					ButtonIndex = MouseButton.Right,
					Pressed = true
				};
				await TriggerAbsorbedActivesAsync(existingOutOfCombatActives, inCombat: false, choiceContext, syntheticBtn);
			}

			SyncDynamicVars();
		}
		finally
		{
			_pendingOutOfCombatAction = false;
			_pendingShopSlotIndices = null;
			_pendingDevilSlotIndices = null;
		}
	}

	private static bool IsAbsorbableActive(RelicModel relic)
	{
		return relic is IClickableRelic && !TreatAsPassiveActiveTypes.Contains(relic.GetType());
	}

	private List<ModelId> GetTriggerableActives(bool inCombat)
	{
		List<ModelId> list = new List<ModelId>();
		foreach (ModelId id in _absorbedActives)
		{
			RelicModel? canonical = ModelDb.GetByIdOrNull<RelicModel>(id);
			if (canonical is not IClickableRelic clickable)
			{
				continue;
			}
			GameActionType actType = clickable.GameActionType;
			if (inCombat)
			{
				if (actType == GameActionType.Combat || actType == GameActionType.CombatPlayPhaseOnly || actType == GameActionType.Any)
				{
					list.Add(id);
				}
			}
			else
			{
				if (actType == GameActionType.NonCombat || actType == GameActionType.Any)
				{
					list.Add(id);
				}
			}
		}
		return list;
	}

	private async Task GrantRandomPassiveStatsAsync()
	{
		for (int i = 0; i < 2; i++)
		{
			int roll = base.Owner.PlayerRng.Rewards.NextInt(0, 5);
			switch (roll)
			{
				case 0:
					_bonusStrength += 1;
					break;
				case 1:
					_bonusDexterity += 1;
					break;
				case 2:
					_bonusMaxHp += 5;
					await CreatureCmd.GainMaxHp(base.Owner.Creature, 5m);
					break;
				case 3:
					_bonusSoulHeart += 3;
					await SoulShieldCommand.GainSoulHeart(base.Owner, 3);
					break;
				default:
					_bonusBlock += 4;
					break;
			}
		}
	}

	private bool IsSingleplayerRun()
	{
		IRunState? runState = base.Owner?.RunState ?? RunManager.Instance?.DebugOnlyGetState();
		return runState == null || runState.Players.Count <= 1;
	}

	/// <summary>
	/// 仅在本地只读扫描当前界面可吞噬遗物的 ModelId 列表与所需费用（不修改任何 UI）。
	/// - 奖励界面 / 单人宝箱房：免费吞噬。
	/// - 商店：仅吞噬当前金币买得起的遗物并记录总金币消耗。
	/// - 恶魔房：仅吞噬当前最大生命买得起（至少保留 1 点最大生命）的遗物并记录总最大生命消耗。
	/// </summary>
	private (List<ModelId> ids, int goldCost, int maxHpCost, bool isDevilDeal, List<int>? shopSlots, List<int>? devilSlots)
		PeekLocalOutOfCombatConsumePlan()
	{
		List<ModelId> ids = new List<ModelId>();

		// 1. 战斗/事件奖励界面（免费，每人独立，联机完全安全）
		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		if (overlayScreen is NRewardsScreen rewardsScreen)
		{
			List<Control>? rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			if (rewardButtons != null)
			{
				foreach (Control ctrl in rewardButtons)
				{
					if (ctrl is NRewardButton btn && btn.Reward is RelicReward relicReward && !relicReward.SuccessfullySelected && relicReward.Relic != null)
					{
						ids.Add(relicReward.Relic.Id);
					}
				}
			}
			return (ids, 0, 0, false, null, null);
		}

		AbstractRoom? room = _currentRoom ?? base.Owner?.RunState?.CurrentRoom;

		// 2. 宝箱房：仅单人模式允许免费全吞（多人宝箱房全员共享选遗物流程，清空会卡死队友）
		if (room is TreasureRoom)
		{
			if (IsSingleplayerRun())
			{
				TreasureRoomRelicSynchronizer? sync = RunManager.Instance?.TreasureRoomRelicSynchronizer;
				if (sync?.CurrentRelics != null)
				{
					foreach (RelicModel relic in sync.CurrentRelics)
					{
						if (relic != null)
						{
							ids.Add(relic.Id);
						}
					}
				}
			}
			return (ids, 0, 0, false, null, null);
		}

		// 3. 商店：按货架顺序仅吞噬当前金币买得起的遗物并扣除对应金币
		if (room is MerchantRoom)
		{
			MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
			int remainingGold = base.Owner?.Gold ?? 0;
			int totalGoldCost = 0;
			List<int> boughtSlots = new List<int>();
			if (inventory != null)
			{
				for (int i = 0; i < inventory.RelicEntries.Count; i++)
				{
					MerchantRelicEntry entry = inventory.RelicEntries[i];
					if (entry.IsStocked && entry.Model != null && entry.Cost <= remainingGold)
					{
						remainingGold -= entry.Cost;
						totalGoldCost += entry.Cost;
						ids.Add(entry.Model.Id);
						boughtSlots.Add(i);
					}
				}
			}
			return (ids, totalGoldCost, 0, false, boughtSlots, null);
		}

		// 4. 恶魔房 / 天使房：恶魔房仅吞噬最大生命买得起（至少保留 1 点最大生命）的遗物；天使房免费吞噬全部陈列遗物且不锁定恶魔交易
		if (room is EventRoom eventRoom && eventRoom.CanonicalEvent is IsaacDevilRoom)
		{
			SanctumOfferBoard? devilInv = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			int remainingMaxHp = base.Owner?.Creature?.MaxHp ?? 0;
			int totalMaxHpCost = 0;
			List<int> boughtSlots = new List<int>();
			if (devilInv != null)
			{
				for (int i = 0; i < devilInv.DevilRelicEntries.Count; i++)
				{
					PactRelicOffer entry = devilInv.DevilRelicEntries[i];
					if (entry.IsStocked && entry.Model != null && entry.Cost < remainingMaxHp)
					{
						remainingMaxHp -= entry.Cost;
						totalMaxHpCost += entry.Cost;
						ids.Add(entry.Model.Id);
						boughtSlots.Add(i);
					}
				}
			}
			return (ids, 0, totalMaxHpCost, ids.Count > 0, null, boughtSlots);
		}

		if (room is EventRoom angelEventRoom && angelEventRoom.CanonicalEvent is IsaacAngelRoom)
		{
			SanctumOfferBoard? angelInv = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			List<int> angelSlots = new List<int>();
			if (angelInv != null)
			{
				for (int i = 0; i < angelInv.DevilRelicEntries.Count; i++)
				{
					PactRelicOffer entry = angelInv.DevilRelicEntries[i];
					if (entry.IsStocked && entry.Model != null)
					{
						ids.Add(entry.Model.Id);
						angelSlots.Add(i);
					}
				}
			}
			return (ids, 0, 0, false, null, angelSlots);
		}

		return (ids, 0, 0, false, null, null);
	}

	/// <summary>
	/// 仅在持有者本地清理刚刚吞噬掉的遗物 UI 槽位（商店/恶魔房仅清空已付费买下的槽位，买不起的保留在货架上）。
	/// 注意：奖励界面绝不调用 rewardsSet.Rewards.Remove(...)，避免联机下剩余奖励的 IndexOf 偏移导致 Choice ID 不同步。
	/// </summary>
	private void RemoveLocalOutOfCombatRelicsUi(List<int>? shopSlots, List<int>? devilSlots, HashSet<Reward>? markedRewards)
	{
		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		if (overlayScreen is NRewardsScreen rewardsScreen)
		{
			List<Control>? rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			Control? container = AccessTools.FieldRefAccess<NRewardsScreen, Control>(rewardsScreen, "_rewardsContainer");

			if (rewardButtons != null && container != null)
			{
				List<Control> toRemoveButtons = new List<Control>();
				foreach (Control ctrl in rewardButtons)
				{
					if (ctrl is NRewardButton btn && btn.Reward is RelicReward relicReward && relicReward.Relic != null)
					{
						bool isTarget = markedRewards != null && markedRewards.Count > 0
							? markedRewards.Contains(relicReward)
							: !relicReward.SuccessfullySelected;
						if (isTarget)
						{
							if (!relicReward.SuccessfullySelected)
							{
								RewardSyncHelper.MarkRewardSelected(relicReward);
							}
							toRemoveButtons.Add(btn);
						}
					}
				}

				foreach (Control btn in toRemoveButtons)
				{
					rewardButtons.Remove(btn);
					if (btn.GetParent() == container)
					{
						container.RemoveChild(btn);
					}
					btn.QueueFree();
				}
				if (toRemoveButtons.Count > 0)
				{
					AccessTools.Method(typeof(NRewardsScreen), "UpdateScreenState")?.Invoke(rewardsScreen, null);
				}
			}
			return;
		}

		AbstractRoom? room = _currentRoom ?? base.Owner?.RunState?.CurrentRoom;

		if (room is TreasureRoom && IsSingleplayerRun())
		{
			TreasureRoomRelicSynchronizer? sync = RunManager.Instance?.TreasureRoomRelicSynchronizer;
			if (sync?.CurrentRelics != null && sync.CurrentRelics.Count > 0)
			{
				List<RelicModel>? currentRelics = AccessTools.FieldRefAccess<TreasureRoomRelicSynchronizer, List<RelicModel>>(sync, "_currentRelics");
				currentRelics?.Clear();
				try
				{
					NTreasureRoom? treasureRoomNode = NRun.Instance?.TreasureRoom;
					if (treasureRoomNode != null && GodotObject.IsInstanceValid(treasureRoomNode))
					{
						NTreasureRoomRelicCollection? relicCollection =
							AccessTools.FieldRefAccess<NTreasureRoom, NTreasureRoomRelicCollection>(treasureRoomNode, "_relicCollection");
						if (relicCollection != null && GodotObject.IsInstanceValid(relicCollection))
						{
							relicCollection.Visible = false;
						}
					}
				}
				catch (Exception ex)
				{
					Log.Warn($"[IsaacPlugin] VoidRelic hiding treasure collection note: {ex.Message}");
				}
			}
			return;
		}

		if (room is MerchantRoom && shopSlots != null)
		{
			MerchantInventory? inventory = NMerchantRoom.Instance?.Inventory?.Inventory;
			if (inventory != null)
			{
				foreach (int idx in shopSlots)
				{
					if (idx >= 0 && idx < inventory.RelicEntries.Count)
					{
						MerchantRelicEntry entry = inventory.RelicEntries[idx];
						if (entry.IsStocked && entry.Model != null)
						{
							AccessTools.Method(typeof(MerchantRelicEntry), "ClearAfterPurchase")?.Invoke(entry, null);
							entry.OnMerchantInventoryUpdated();
						}
					}
				}
			}
			return;
		}

		if (room is EventRoom eventRoom && (eventRoom.CanonicalEvent is IsaacDevilRoom || eventRoom.CanonicalEvent is IsaacAngelRoom) && devilSlots != null)
		{
			SanctumOfferBoard? devilInv = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard;
			if (devilInv != null)
			{
				foreach (int idx in devilSlots)
				{
					if (idx >= 0 && idx < devilInv.DevilRelicEntries.Count)
					{
						PactRelicOffer entry = devilInv.DevilRelicEntries[idx];
						if (entry.IsStocked && entry.Model != null)
						{
							AccessTools.Method(typeof(PactRelicOffer), "ClearAfterPurchase")?.Invoke(entry, null);
							entry.OnMerchantInventoryUpdated();
						}
					}
				}
			}
		}
	}

	private async Task TriggerAbsorbedActivesAsync(
		List<ModelId> idsToTrigger,
		bool inCombat,
		PlayerChoiceContext playerChoiceContext,
		InputEventMouseButton eventMouseButton)
	{
		List<ModelId> singleUseConsumed = new List<ModelId>();

		foreach (ModelId id in idsToTrigger)
		{
			try
			{
				RelicModel? canonical = ModelDb.GetByIdOrNull<RelicModel>(id);
				if (canonical == null)
				{
					continue;
				}

				RelicModel temp = (RelicModel)canonical.ToMutable();
				if (temp is not IClickableRelic clickable)
				{
					continue;
				}

				AccessTools.PropertySetter(typeof(RelicModel), nameof(RelicModel.Owner))?.Invoke(temp, new object[] { base.Owner });
				FieldInfo? roomField = AccessTools.Field(temp.GetType(), "_currentRoom");
				if (roomField != null)
				{
					roomField.SetValue(temp, _currentRoom ?? base.Owner?.RunState?.CurrentRoom);
				}

				if (temp is IChargeableRelic chargeable && temp.DynamicVars.ContainsKey("Charge"))
				{
					int requiredCharge = (int)Math.Ceiling(temp.DynamicVars["Charge"].BaseValue);
					FieldInfo? chargeField = AccessTools.Field(typeof(IChargeableRelic), "_currentCharge");
					chargeField?.SetValue(chargeable, Math.Max(requiredCharge, 1));
				}

				if (temp is GoldenRazor goldenRazor)
				{
					if (base.Owner.Gold < GoldenRazor.BaseGoldCost)
					{
						continue;
					}
					goldenRazor.PrepareForExternalTrigger();
				}
				else if (temp is MagicFingers magicFingers)
				{
					if (base.Owner.Gold < MagicFingers.GoldCost)
					{
						continue;
					}
					magicFingers.PrepareForExternalTrigger();
				}
				else if (temp is GuppysPaw)
				{
					if (base.Owner.Creature.MaxHp <= GuppysPaw.MaxHpSacrifice)
					{
						continue;
					}
				}
				else if (temp is AlabasterBox)
				{
					temp.Status = RelicStatus.Active;
				}

				PlayerChoiceContext ctxToUse = playerChoiceContext;
				if (clickable.TargetType == TargetType.AnyEnemy)
				{
					ICombatState? combatState = base.Owner?.Creature?.CombatState;
					List<Creature> aliveEnemies = combatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
					if (!inCombat || aliveEnemies.Count == 0)
					{
						continue;
					}
					Creature target = aliveEnemies[base.Owner!.RunState.Rng.CombatTargets.NextInt(aliveEnemies.Count)];
					ActivateRelicCmdAction syntheticAction = new ActivateRelicCmdAction(temp, clickable.GameActionType, eventMouseButton, target);
					ctxToUse = new GameActionPlayerChoiceContext(syntheticAction);
				}

				await clickable.OnRightClick(ctxToUse, eventMouseButton);

				if (SingleUseActiveTypes.Contains(temp.GetType()) && (!(temp is AlabasterBox) || temp.IsUsedUp))
				{
					singleUseConsumed.Add(id);
				}
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] VoidRelic failed while triggering absorbed active {id}: {ex.Message}");
			}
		}

		foreach (ModelId used in singleUseConsumed)
		{
			_absorbedActives.Remove(used);
		}
	}
}
