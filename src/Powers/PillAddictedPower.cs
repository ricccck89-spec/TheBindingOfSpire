using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Addicted!: Risk-reward combat modifier — take 50%/100% more incoming attack damage,
/// but also deal 25%/50% more outgoing attack damage (Amount = 50 normal, 100 horse).
/// </summary>
public sealed class PillAddictedPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (!props.IsPoweredAttack())
		{
			return 1m;
		}
		if (target == base.Owner)
		{
			return 1m + base.Amount / 100m;
		}
		if (dealer == base.Owner)
		{
			return 1m + base.Amount / 200m;
		}
		return 1m;
	}
}
