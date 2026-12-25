using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class KeepersGift : RelicModel, IClickableRelic
{
	private const int MaxStoredBattles = 5;

	private bool _wasUsed;
	private int _storedBattles;

	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => !_wasUsed;

	public override bool IsUsedUp => _wasUsed;

	public override bool ShowCounter => !_wasUsed && _storedBattles > 0;

	public override int DisplayAmount => Math.Min(_storedBattles, MaxStoredBattles);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("ShopBonusGold", 50m),
		new IntVar("RestHealPct", 20m),
		new IntVar("EventHpCostPct", 10m),
		new IntVar("RKeyChance", 5m),
		new IntVar("GoldPerBattle", 25m),
		new IntVar("MaxBonusGold", 125m),
		new IntVar("GuaranteeBattles", MaxStoredBattles)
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
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int StoredBattles
	{
		get => _storedBattles;
		set
		{
			AssertMutable();
			_storedBattles = Math.Clamp(value, 0, MaxStoredBattles);
			InvokeDisplayAmountChanged();
		}
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (!_wasUsed && _storedBattles < MaxStoredBattles)
		{
			StoredBattles = _storedBattles + 1;
			Flash();
		}
		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || _wasUsed || Owner == null)
		{
			return;
		}

		WasUsed = true;
		Status = RelicStatus.Disabled;

		Rng rng = Owner.PlayerRng.Rewards;
		AbstractRoom? currentRoom = Owner.RunState?.CurrentRoom;
		int savedBattles = Math.Min(_storedBattles, MaxStoredBattles);
		int totalGoldGain = savedBattles * DynamicVars["GoldPerBattle"].IntValue;

		List<RelicModel> rewardRelics = [];
		HashSet<ModelId> pickedIds = new(Owner.Relics.Select(relic => relic.Id));
		bool hasRKeyRoll = false;
		bool guaranteedRareEligible = true;

		if (currentRoom is MerchantRoom)
		{
			// 商店房：3 件商店池遗物 + 50 金币
			totalGoldGain += DynamicVars["ShopBonusGold"].IntValue;
			for (int i = 0; i < 3; i++)
			{
				rewardRelics.Add(PullUniqueRelic(RelicRarity.Shop, pickedIds));
			}
		}
		else if (currentRoom is TreasureRoom || currentRoom is CombatRoom { RoomType: RoomType.Elite or RoomType.Boss })
		{
			// 精英战后 / Boss 战后 / 宝箱房：2 稀有 + 1 罕见
			guaranteedRareEligible = false;
			rewardRelics.Add(PullUniqueRelic(RelicRarity.Rare, pickedIds));
			rewardRelics.Add(PullUniqueRelic(RelicRarity.Rare, pickedIds));
			rewardRelics.Add(PullUniqueRelic(RelicRarity.Uncommon, pickedIds));
		}
		else if (currentRoom is RestSiteRoom)
		{
			// 篝火休息房：天使/防御池 + 回复 20% 最大生命
			guaranteedRareEligible = false;
			rewardRelics.AddRange(PickFromPoolOrFallback(
				IsaacPlugin.BuildAngelPoolSnapshot(),
				3,
				pickedIds,
				rng,
				useQualityWeights: true,
				fallbackRarity: RelicRarity.Rare));

			int healAmount = Math.Max(1, (int)Math.Round(Owner.Creature.MaxHp * (DynamicVars["RestHealPct"].BaseValue / 100m)));
			await CreatureCmd.Heal(Owner.Creature, healAmount);
		}
		else if (currentRoom is EventRoom eventRoom)
		{
			guaranteedRareEligible = false;
			if (eventRoom.CanonicalEvent is IsaacPlanetarium)
			{
				// 星象房：星象池 3 选 1
				rewardRelics.AddRange(PickFromPoolOrFallback(
					IsaacPlanetarium.GetAllPlanetariumRelics(),
					3,
					pickedIds,
					rng,
					useQualityWeights: false,
					fallbackRarity: RelicRarity.Rare));
			}
			else if (eventRoom.CanonicalEvent is IsaacAngelRoom)
			{
				// 天使房：天使池 3 选 1
				rewardRelics.AddRange(PickFromPoolOrFallback(
					IsaacPlugin.BuildAngelPoolSnapshot(),
					3,
					pickedIds,
					rng,
					useQualityWeights: true,
					fallbackRarity: RelicRarity.Rare));
			}
			else
			{
				// 恶魔房或普通事件房：恶魔/神秘池 + 5% RKey，付 10% 生命（不致死）
				rewardRelics.AddRange(PickFromPoolOrFallback(
					IsaacPlugin.BuildDevilPoolSnapshot(),
					3,
					pickedIds,
					rng,
					useQualityWeights: true,
					fallbackRarity: RelicRarity.Rare));

				// 全队同步消耗本次 PlayerRng.Rewards，避免联机 RNG 偏移
				if (rng.NextFloat() < (float)(DynamicVars["RKeyChance"].BaseValue / 100m))
				{
					rewardRelics[1] = ModelDb.Relic<RKey>();
					hasRKeyRoll = true;
				}

				int hpCost = Math.Max(1, (int)Math.Ceiling(Owner.Creature.MaxHp * (DynamicVars["EventHpCostPct"].BaseValue / 100m)));
				int safeCost = Math.Min(hpCost, Math.Max(0, Owner.Creature.CurrentHp - 1));
				if (safeCost > 0)
				{
					await CreatureCmd.Damage(
						playerChoiceContext,
						Owner.Creature,
						safeCost,
						ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
						Owner.Creature);
				}
			}
		}
		else
		{
			// 常规路：稳健常规池 3 选 1
			for (int i = 0; i < 3; i++)
			{
				RelicRarity rolledRarity = RelicFactory.RollRarity(rng);
				rewardRelics.Add(PullUniqueRelic(rolledRarity, pickedIds));
			}
		}

		// 忍满 5 场保底至少 1 件稀有遗物（不覆盖 RKey 或已含 Rare）
		if (savedBattles >= MaxStoredBattles && guaranteedRareEligible && rewardRelics.Count >= 3)
		{
			bool alreadyHasRare = rewardRelics.Any(relic => relic.Rarity == RelicRarity.Rare);
			if (!alreadyHasRare)
			{
				int replaceIndex = hasRKeyRoll ? 2 : 0;
				rewardRelics[replaceIndex] = PullUniqueRelic(RelicRarity.Rare, pickedIds);
			}
		}

		if (totalGoldGain > 0)
		{
			await PlayerCmd.GainGold(totalGoldGain, Owner);
		}

		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_CHEST_OPEN, 0.72f);
		if (LocalContext.IsMe(Owner))
		{
			bool wasMapOpen = NMapScreen.Instance?.IsOpen == true;
			if (wasMapOpen)
			{
				NMapScreen.Instance!.Close(animateOut: false);
			}

			NOverlayStack.Instance?.Push(RelicChoiceView.Create(Owner, rewardRelics, reopenMapOnClose: wasMapOpen));
		}
	}

	private RelicModel PullUniqueRelic(RelicRarity rarity, HashSet<ModelId> pickedIds)
	{
		RelicModel pulled = RelicFactory.PullNextRelicFromBack(Owner, rarity, candidate => !pickedIds.Contains(candidate.Id));
		pickedIds.Add(pulled.Id);
		return pulled;
	}

	private List<RelicModel> PickFromPoolOrFallback(
		IEnumerable<ModelId> sourcePool,
		int count,
		HashSet<ModelId> pickedIds,
		Rng rng,
		bool useQualityWeights,
		RelicRarity fallbackRarity)
	{
		List<ModelId> candidates = sourcePool
			.Distinct()
			.Where(id => !pickedIds.Contains(id))
			.ToList();

		List<RelicModel> result = [];
		if (candidates.Count > 0)
		{
			List<ModelId> selectedIds;
			if (useQualityWeights)
			{
				selectedIds = DevilAngelPoolHelper.PickWeightedRelics(candidates, Math.Min(count, candidates.Count), rng, maxQ4PerRoom: 1);
			}
			else
			{
				selectedIds = [];
				List<ModelId> remaining = [.. candidates];
				while (selectedIds.Count < count && remaining.Count > 0)
				{
					int idx = rng.NextInt(remaining.Count);
					selectedIds.Add(remaining[idx]);
					remaining.RemoveAt(idx);
				}
			}

			foreach (ModelId id in selectedIds)
			{
				RelicModel? model = ModelDb.GetByIdOrNull<RelicModel>(id);
				if (model != null)
				{
					pickedIds.Add(model.Id);
					result.Add(model);
				}
			}
		}

		while (result.Count < count)
		{
			RelicModel fallback = RelicFactory.PullNextRelicFromBack(Owner, fallbackRarity, candidate => !pickedIds.Contains(candidate.Id));
			if (fallback.Id.Equals(ModelDb.GetId<Circlet>()))
			{
				fallback = RelicFactory.PullNextRelicFromBack(Owner, RelicRarity.Uncommon, candidate => !pickedIds.Contains(candidate.Id));
			}
			pickedIds.Add(fallback.Id);
			result.Add(fallback);
		}

		return result;
	}
}
