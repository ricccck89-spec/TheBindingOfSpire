using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

public class ScapegoatPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("DieForYouAmount", 1m)
	];

	public override int DisplayAmount => (int)DynamicVars["DieForYouAmount"].PreviewValue;

	public override bool ShouldAllowHitting(Creature creature) => creature.IsAlive;

	public override Creature ModifyUnblockedDamageTarget(Creature target, decimal amount, ValueProp props, Creature? __)
	{
		DynamicVar dieForYouVar = DynamicVars["DieForYouAmount"];
		int remainingInterceptions = (int)dieForYouVar.PreviewValue;
		Creature? petOwnerCreature = Owner.PetOwner?.Creature;

		if (dieForYouVar.PreviewValue > 0m && amount > 0m && target == petOwnerCreature)
		{
			dieForYouVar.PreviewValue--;
			InvokeDisplayAmountChanged();
		}

		bool shouldIntercept = target == petOwnerCreature
			&& !Owner.IsDead
			&& IsPoweredAttack(props)
			&& remainingInterceptions > 0;
		return shouldIntercept ? Owner : target;
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != Owner.Side)
		{
			return Task.CompletedTask;
		}

		DynamicVars["DieForYouAmount"].BaseValue = 1m;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private static bool IsPoweredAttack(ValueProp props)
	{
		return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
	}
}
