using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Broadcast Commandment (Cowardice): lasts 1 turn.
/// If no Attack card is played by the player side during the turn,
/// Dogma gains Strength equal to this power's amount (default 3) at turn end.
/// </summary>
public class DogmaCommandmentCowardicePower : PowerModel
{
	private bool _attackPlayedThisTurn;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay.Card.Type == CardType.Attack && cardPlay.Card.Owner?.Creature?.Side == CombatSide.Player)
		{
			_attackPlayedThisTurn = true;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player || base.Owner == null || !base.Owner.IsAlive)
		{
			return;
		}
		if (!_attackPlayedThisTurn)
		{
			Flash();
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner, base.Amount, base.Owner, null);
		}
		await PowerCmd.Remove(this);
	}
}
