using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Shot Speed Down: Next attack deals -N% damage (25% normal, 50% horse).
/// </summary>
public sealed class PillShotSpeedDownPower : PowerModel
{
	private sealed class Data
	{
		public AttackCommand? CommandToModify;
	}

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override object InitInternalData()
	{
		return new Data();
	}

	public override Task BeforeAttack(AttackCommand command)
	{
		Data data = GetInternalData<Data>();
		if (data.CommandToModify == null && command.Attacker == base.Owner && command.DamageProps.IsPoweredAttack())
		{
			data.CommandToModify = command;
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner || !props.IsPoweredAttack())
		{
			return 1m;
		}
		Data data = GetInternalData<Data>();
		if (data.CommandToModify != null && cardSource != null && cardSource != data.CommandToModify.ModelSource)
		{
			return 1m;
		}
		if (data.CommandToModify != null && data.CommandToModify.Attacker != dealer)
		{
			return 1m;
		}
		return Math.Max(0m, 1m - base.Amount / 100m);
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		Data data = GetInternalData<Data>();
		if (command == data.CommandToModify)
		{
			await PowerCmd.Remove(this);
		}
	}
}
