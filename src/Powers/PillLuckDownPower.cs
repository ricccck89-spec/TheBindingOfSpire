using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Luck Down: Reduces the next Block gained this combat by N.
/// </summary>
public sealed class PillLuckDownPower : PowerModel
{
	private bool _consumedThisBlock;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override decimal ModifyBlockAdditive(Creature target, decimal block, ValueProp props, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (target != base.Owner || _consumedThisBlock || block <= 0m || props.HasFlag(ValueProp.Unpowered))
		{
			return 0m;
		}
		return -base.Amount;
	}

	public override async Task AfterBlockGained(Creature creature, decimal amount, ValueProp props, CardModel? cardSource)
	{
		if (creature == base.Owner && !_consumedThisBlock && !props.HasFlag(ValueProp.Unpowered))
		{
			_consumedThisBlock = true;
			await PowerCmd.Remove(this);
		}
	}
}
