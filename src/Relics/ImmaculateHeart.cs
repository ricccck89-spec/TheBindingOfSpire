using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class ImmaculateHeart : RelicModel
{
	private const decimal BurstDamage = 14m;
	private const decimal BurstHeal = 3m;
	private const int MaxBurstHealsPerCombat = 2;

	private int _burstHealsThisCombat;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 300;

	public override bool ShowCounter => CombatManager.Instance.IsInProgress;

	public override int DisplayAmount => Owner?.Creature?.GetPowerAmount<ImmaculateHeartPower>() ?? 0;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(7m),
		new DamageVar(BurstDamage, ValueProp.Unblockable | ValueProp.Unpowered),
		new HealVar(BurstHeal)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<ImmaculateHeartPower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);
	}

	public override Task BeforeCombatStart()
	{
		_burstHealsThisCombat = 0;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Owner != Owner
			|| cardPlay.Card.Type != CardType.Attack
			|| !cardPlay.IsFirstInSeries
			|| Owner.Creature.IsDead)
		{
			return;
		}

		int effectiveCost = Math.Max(cardPlay.Resources.EnergySpent, cardPlay.Card.EnergyCost.GetResolved());
		int gain = effectiveCost >= 2 ? 2 : 1;
		int current = Owner.Creature.GetPowerAmount<ImmaculateHeartPower>();
		int next = Math.Min(ImmaculateHeartPower.MaxTears, current + gain);

		if (next >= ImmaculateHeartPower.MaxTears)
		{
			if (Owner.Creature.GetPower<ImmaculateHeartPower>() is { } existing)
			{
				await PowerCmd.Remove(existing);
			}

			Status = RelicStatus.Normal;
			InvokeDisplayAmountChanged();
			await TriggerSacredSalvoAsync(choiceContext);
			return;
		}

		int delta = next - current;
		if (delta > 0)
		{
			await PowerCmd.Apply<ImmaculateHeartPower>(choiceContext, Owner.Creature, delta, Owner.Creature, null);
		}

		Status = next >= ImmaculateHeartPower.MaxTears - 1 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (power is ImmaculateHeartPower && power.Owner == Owner?.Creature)
		{
			int stacks = Owner.Creature.GetPowerAmount<ImmaculateHeartPower>();
			Status = stacks >= ImmaculateHeartPower.MaxTears - 1 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_burstHealsThisCombat = 0;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private async Task TriggerSacredSalvoAsync(PlayerChoiceContext choiceContext)
	{
		Flash();
		IsaacAttackVfx.PlaySaturnusOrbitBarrage(Owner.Creature);
		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner.Creature,
			"ImmaculateHeartSalvo",
			new Color(0.95f, 0.98f, 1.0f, 0.72f),
			maxScale: 3.1f,
			duration: 0.48f,
			AudioClipIds.RELIC_SUPERHOLY,
			0.55f);

		List<Creature> enemies = Owner.Creature.CombatState.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList();

		if (enemies.Count > 0)
		{
			await CreatureCmd.Damage(
				choiceContext,
				enemies,
				DynamicVars.Damage.BaseValue,
				ValueProp.Unblockable | ValueProp.Unpowered,
				Owner.Creature);

			foreach (Creature enemy in enemies)
			{
				if (enemy.IsAlive)
				{
					await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, 1m, Owner.Creature, null);
				}
			}
		}

		if (_burstHealsThisCombat < MaxBurstHealsPerCombat && Owner.Creature.IsAlive)
		{
			_burstHealsThisCombat++;
			await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
		}
	}
}
