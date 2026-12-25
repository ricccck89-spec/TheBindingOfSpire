using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Tracks gold stolen by Bumbino. Wiki threshold: 12 cents triggers item drop + peaceful departure.
/// </summary>
public class BumbinoGreedPower : PowerModel
{
	public const int SatisfiedGoal = 12;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Goal", SatisfiedGoal)
	];

	public override int DisplayAmount => Math.Max(Amount, 0);
}
