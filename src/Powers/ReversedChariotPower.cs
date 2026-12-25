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

public class ReversedChariotPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("OmegaAmount", 50m)
	];

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player)
		{
			return;
		}

		Flash();
		int omegaAmount = DynamicVars["OmegaAmount"].IntValue;
		await CreatureCmd.GainBlock(Owner, omegaAmount, ValueProp.Unpowered, null);
		await CreatureCmd.Damage(choiceContext, Owner.CombatState.HittableEnemies, omegaAmount, ValueProp.Unpowered, Owner);
		await PowerCmd.Decrement(this);
	}

	public override bool ShouldPlay(CardModel card, AutoPlayType _) => card.Owner.Creature != Owner;
}
