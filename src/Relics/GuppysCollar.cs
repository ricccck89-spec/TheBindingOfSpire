using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GuppysCollar : RelicModel
{
	private static readonly int[] ReviveChanceTable = [50, 25, 12, 0];

	private bool _lowHpTriggeredThisCombat;
	private int _revivesThisCombat;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 150;

	public override bool ShowCounter => true;

	public override int DisplayAmount => GetCurrentReviveChance();

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new HealVar(1m),
		new BlockVar(12m, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	private int GetCurrentReviveChance() =>
		_revivesThisCombat < ReviveChanceTable.Length ? ReviveChanceTable[_revivesThisCombat] : 0;

	public override Task BeforeCombatStart()
	{
		_lowHpTriggeredThisCombat = false;
		_revivesThisCombat = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (_lowHpTriggeredThisCombat
			|| !CombatManager.Instance.IsInProgress
			|| creature != Owner.Creature
			|| delta >= 0m
			|| !creature.IsAlive
			|| creature.CurrentHp <= 0
			|| creature.MaxHp <= 0)
		{
			return;
		}

		if (creature.CurrentHp * 100 <= creature.MaxHp * 30)
		{
			_lowHpTriggeredThisCombat = true;
			Flash();
			await SoulShieldCommand.GainSoulHeart(Owner, 6);
			Creature fly = await PlayerCmd.AddPet<Fly>(Owner);
			await fly.Monster.AfterAddedToRoom();
		}
	}

	public override bool ShouldDieLate(Creature creature)
	{
		if (creature != Owner.Creature)
		{
			return true;
		}

		int chance = GetCurrentReviveChance();
		if (chance <= 0)
		{
			return true;
		}

		int roll = Owner.RunState.Rng.Niche.NextInt(0, 100);
		return roll >= chance;
	}

	public override async Task AfterPreventingDeath(Creature creature)
	{
		Flash();
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.ONE_UP_THEREMIN, 0.7f);

		_revivesThisCombat++;
		InvokeDisplayAmountChanged();

		int healToOne = Math.Max(1, (int)DynamicVars.Heal.BaseValue - creature.CurrentHp);
		await CreatureCmd.Heal(creature, healToOne);

		if (CombatManager.Instance.IsInProgress)
		{
			await CreatureCmd.GainBlock(creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_lowHpTriggeredThisCombat = false;
		_revivesThisCombat = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
