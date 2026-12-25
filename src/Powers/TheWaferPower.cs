using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

public class TheWaferPower : PowerModel
{
	private const decimal SoftCapThreshold = 6m;
	private const decimal HeavyHitTrigger = 10m;
	private const decimal HeavyHitCap = 8m;

	private bool _heavyCapUsedThisTurn;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	internal static bool IsSelfDamage(
		Creature owner,
		Creature? dealer,
		CardModel? cardSource,
		ValueProp props,
		ICombatState? combatState)
	{
		if (dealer == owner)
		{
			return true;
		}

		if (dealer == null && cardSource != null && cardSource.Owner == owner.Player)
		{
			return true;
		}

		if (dealer == null
			&& props.HasFlag(ValueProp.Unblockable)
			&& props.HasFlag(ValueProp.Unpowered)
			&& (combatState == null || combatState.CurrentSide == owner.Side))
		{
			return true;
		}

		return false;
	}

	internal static decimal HalveSelfDamage(decimal amount)
	{
		return amount > 1m ? Math.Max(1m, Math.Floor(amount / 2m)) : amount;
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner?.Side)
		{
			_heavyCapUsedThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyHpLostBeforeOstyLate(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		if (target != Owner || amount <= 0m)
		{
			return amount;
		}

		if (IsSelfDamage(Owner, dealer, cardSource, props, CombatState))
		{
			decimal reducedSelf = HalveSelfDamage(amount);
			if (timing == DamagePreviewTiming.None && reducedSelf < amount)
			{
				Flash();
			}

			return reducedSelf;
		}

		if (amount > HeavyHitTrigger && !_heavyCapUsedThisTurn)
		{
			if (timing == DamagePreviewTiming.None)
			{
				_heavyCapUsedThisTurn = true;
				Flash();
			}

			return HeavyHitCap;
		}

		if (amount > SoftCapThreshold)
		{
			decimal halvedExcess = SoftCapThreshold + Math.Floor((amount - SoftCapThreshold) / 2m);
			if (timing == DamagePreviewTiming.None && halvedExcess < amount)
			{
				Flash();
			}

			return halvedExcess;
		}

		return amount;
	}
}
