using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

public class ImmaculateHeartPower : PowerModel
{
	public const int MaxTears = 6;
	public const int MaxSpendOnHit = 2;
	public const int BlockPerTear = 4;
	public const int RetaliatePerTear = 6;

	private bool _retaliating;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("DamageReduction", BlockPerTear),
		new IntVar("CounterDamage", RetaliatePerTear)
	];

	public override decimal ModifyDamageAdditive(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (target != Owner
			|| Amount <= 0
			|| dealer == null
			|| dealer.Side == Owner.Side
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return 0m;
		}

		int spend = Math.Min(Amount, MaxSpendOnHit);
		return -(spend * BlockPerTear);
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (_retaliating
			|| target != Owner
			|| Amount <= 0
			|| dealer == null
			|| dealer.Side == Owner.Side
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		int spend = Math.Min(Amount, MaxSpendOnHit);
		Flash();

		if (spend >= Amount)
		{
			await PowerCmd.Remove(this);
		}
		else
		{
			await PowerCmd.ModifyAmount(choiceContext, this, -spend, Owner, null, silent: true);
		}

		if (dealer.IsAlive)
		{
			_retaliating = true;
			try
			{
				IsaacAttackVfx.PlayTearSplitBurst(dealer, new Color(0.95f, 0.98f, 1.0f), detonatorSfx: false);
				await CreatureCmd.Damage(
					choiceContext,
					dealer,
					spend * RetaliatePerTear,
					ValueProp.Unblockable | ValueProp.Unpowered,
					Owner);
			}
			finally
			{
				_retaliating = false;
			}
		}
	}
}
