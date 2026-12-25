using System.Collections.Generic;
using System.Threading.Tasks;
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
/// Dogma Phase 2 Spin Dash afterimage: reduces incoming attack damage by 50%.
/// Decrements by 1 on each powered attack hit (3 hits break the afterimage).
/// </summary>
public class DogmaAfterimagePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[1]
	{
		new DynamicVar("DamageReduction", 50m)
	};

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (target == base.Owner && IsPoweredAttack(props))
		{
			return 0.5m;
		}
		return 1m;
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == base.Owner && IsPoweredAttack(props) && base.Owner.IsAlive)
		{
			Flash();
			await PowerCmd.Decrement(this);
		}
	}

	private static bool IsPoweredAttack(ValueProp props)
	{
		return props.HasFlag(ValueProp.Move) && !props.HasFlag(ValueProp.Unpowered);
	}
}
