using System;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Tracks The Heretic's active ritual stacks boosted by surviving Purple Cultists.
/// </summary>
public class HereticRitualPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override int DisplayAmount => Math.Max(Amount, 0);
}
