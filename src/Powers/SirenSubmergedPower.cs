using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Siren's black-smoke submerge state (1 turn): reduces incoming Attack damage by 50%
/// while lurking beneath the floor before lunging out for a 5-hit blood fan slash.
/// Replaces the uninteractive 2-turn Intangible stall.
/// </summary>
public class SirenSubmergedPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("DamageReduction", 50m)
	];

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (target == Owner && props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered))
		{
			return 0.5m;
		}
		return 1m;
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Enemy && Owner != null && Owner.IsAlive)
		{
			await PowerCmd.Remove(this);
		}
	}
}
