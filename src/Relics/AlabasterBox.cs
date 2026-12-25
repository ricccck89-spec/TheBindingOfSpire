using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Hooks;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class AlabasterBox : RelicModel, IClickableRelic, ISoulShieldGainListener
{
	private const int ChargeGoal = 12;

	private int _counter;
	private int _absorbedBuffer;
	private bool _wasUsed;
	private bool _lostRedHpThisCombat;
	private int _redHpBeforeDamage;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _counter;

	public bool Activated => !_wasUsed && Status == RelicStatus.Active;

	public override bool IsUsedUp => _wasUsed;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("ChargeGoal", ChargeGoal),
		new IntVar("FlawlessCharge", 2m),
		new IntVar("SoulHeart", 12m),
		new IntVar("BonusHeal", 10m),
		new IntVar("BonusSoulHeart", 6m)
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			Log.Info($"Saved counter: {value}");
			_counter = Math.Clamp(value, 0, ChargeGoal);
			if (!_wasUsed && _counter >= ChargeGoal)
			{
				Status = RelicStatus.Active;
			}
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int AbsorbedBuffer
	{
		get => _absorbedBuffer;
		set
		{
			AssertMutable();
			_absorbedBuffer = Math.Clamp(value, 0, 1);
		}
	}

	[SavedProperty]
	public bool WasUsed
	{
		get => _wasUsed;
		set
		{
			AssertMutable();
			_wasUsed = value;
			if (_wasUsed)
			{
				Status = RelicStatus.Disabled;
			}
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || _wasUsed || Status != RelicStatus.Active)
		{
			return;
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.72f);

		WasUsed = true;
		Status = RelicStatus.Disabled;

		await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["SoulHeart"].IntValue);

		// 全队使用确定性天使遗物池（排除持有者已拥有遗物）生成 3 件候选
		List<ModelId> pool = IsaacPlugin.BuildAngelPoolSnapshot()
			.Where(id => !Owner.Relics.Any(owned => owned.Id.Equals(id)))
			.Distinct()
			.ToList();

		List<ModelId> candidateIds = DevilAngelPoolHelper.PickWeightedRelics(
			pool,
			3,
			Owner.RunState.Rng.TreasureRoomRelics,
			maxQ4PerRoom: 1);

		while (candidateIds.Count < 3)
		{
			candidateIds.Add(ModelDb.GetId<Circlet>());
		}

		List<RelicModel> candidates = candidateIds
			.Select(id => ModelDb.GetById<RelicModel>(id).ToMutable())
			.ToList();

		List<RelicModel> chosenRelics = new List<RelicModel>(2);
		bool isSinglePlayer = Owner.RunState.Players.Count <= 1;

		if (isSinglePlayer && LocalContext.IsMe(Owner))
		{
			List<RelicModel> remaining = new List<RelicModel>(candidates);
			for (int pickIndex = 0; pickIndex < 2 && remaining.Count > 0; pickIndex++)
			{
				RelicModel? picked = await RelicChooseOverlay.PickAsync(
					remaining,
					$"雪花石膏盒 ({pickIndex + 1}/2) / Alabaster Box ({pickIndex + 1}/2)",
					enableFilters: false,
					subtitleText: $"从 {remaining.Count} 件圣殿遗物中选择 1 件 / Choose 1 of {remaining.Count} Angel relics");
				picked ??= remaining[0];
				chosenRelics.Add(picked);
				remaining.Remove(picked);
			}
		}
		else
		{
			chosenRelics.AddRange(candidates.Take(2));
		}

		foreach (RelicModel chosen in chosenRelics)
		{
			if (IsaacPlugin.modSave.AngelRelicPool != null && IsaacPlugin.modSave.AngelRelicPool.Contains(chosen.Id))
			{
				IsaacPlugin.modSave.AngelRelicPool.Remove(chosen.Id);
			}
			RelicModel toObtain = chosen.IsMutable ? chosen : chosen.ToMutable();
			await RelicCmd.Obtain(toObtain, Owner);
		}

		bool hasDevilDeal = IsaacPlugin.modSave.DealWithDevil.Values.Any(madeDeal => madeDeal);
		if (!hasDevilDeal)
		{
			await CreatureCmd.Heal(Owner.Creature, DynamicVars["BonusHeal"].BaseValue);
			await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["BonusSoulHeart"].IntValue);
		}
	}

	public override Task AfterObtained()
	{
		IsaacPlugin.modSave.SoulHeart.TryGetValue(Owner.NetId, out int currentSoul);
		IsaacPlugin.modSave.SoulHeart[Owner.NetId] = BeforeGainSoulHeart(Owner, currentSoul);

		Action<int, int>? onHpChanged = AccessTools.FieldRefAccess<Creature, Action<int, int>?>(Owner.Creature, "CurrentHpChanged");
		onHpChanged?.Invoke(Owner.Creature.CurrentHp, Owner.Creature.CurrentHp);
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		_lostRedHpThisCombat = false;
		_redHpBeforeDamage = Owner?.Creature?.CurrentHp ?? 0;
		return Task.CompletedTask;
	}

	public override Task BeforeDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target == Owner?.Creature)
		{
			_redHpBeforeDamage = target.CurrentHp;
		}
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target == Owner?.Creature && target.CurrentHp < _redHpBeforeDamage)
		{
			_lostRedHpThisCombat = true;
		}
		return Task.CompletedTask;
	}

	public override Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature == Owner?.Creature && CombatManager.Instance.IsInProgress && delta < 0m)
		{
			_lostRedHpThisCombat = true;
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		if (!_wasUsed && _counter < ChargeGoal && !_lostRedHpThisCombat && Owner.Creature.IsAlive)
		{
			Flash();
			AddCharge(DynamicVars["FlawlessCharge"].IntValue);
		}
		_lostRedHpThisCombat = false;
		return Task.CompletedTask;
	}

	public int BeforeGainSoulHeart(Player player, int amount)
	{
		if (_wasUsed || Status == RelicStatus.Disabled || _counter >= ChargeGoal || player != Owner || amount <= 0)
		{
			return amount;
		}

		int neededPoints = Math.Max(0, (ChargeGoal - _counter) * 2 - _absorbedBuffer);
		int absorb = Math.Min(amount / 2, neededPoints);
		if (absorb <= 0)
		{
			return amount;
		}

		_absorbedBuffer += absorb;
		int gainedCharges = _absorbedBuffer / 2;
		_absorbedBuffer %= 2;
		if (gainedCharges > 0)
		{
			AddCharge(gainedCharges);
		}

		return amount - absorb;
	}

	private void AddCharge(int delta)
	{
		if (delta <= 0 || _wasUsed)
		{
			return;
		}

		_counter = Math.Min(ChargeGoal, _counter + delta);
		if (_counter >= ChargeGoal)
		{
			_absorbedBuffer = 0;
			Status = RelicStatus.Active;
		}
		InvokeDisplayAmountChanged();
	}
}
