using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Faithful Osty-style tanking power for Punching Bag and all FamiliarTankRelic pets:
/// while alive, cleanly redirects all incoming unblocked enemy attacks targeting its owner to itself
/// without mutating state during damage preview calculations.
/// </summary>
public class ScapegoatPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	public override bool ShouldAllowHitting(Creature creature) => creature.IsAlive;

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? __)
	{
		Creature? petOwnerCreature = Owner.PetOwner?.Creature;
		if (target == petOwnerCreature && !Owner.IsDead && IsPoweredAttack(props))
		{
			return Owner;
		}
		return target;
	}

	private static bool IsPoweredAttack(ValueProp props)
	{
		return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
	}
}
