using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Broadcast Commandment (Greed / Option A): lasts 1 turn.
/// Whenever a player draws an extra card outside natural start-of-turn hand draw,
/// Dogma gains Block equal to this power's amount (default 4).
/// </summary>
public class DogmaCommandmentGreedPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterCardDrawn(PlayerChoiceContext choiceContext, CardModel card, bool fromHandDraw)
	{
		if (fromHandDraw || base.Owner == null || !base.Owner.IsAlive)
		{
			return;
		}
		if (card.Owner?.Creature == null || card.Owner.Creature.Side != CombatSide.Player)
		{
			return;
		}
		Flash();
		await CreatureCmd.GainBlock(base.Owner, base.Amount, ValueProp.Unpowered, null);
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player && base.Owner != null && base.Owner.IsAlive)
		{
			await PowerCmd.Remove(this);
		}
	}
}
