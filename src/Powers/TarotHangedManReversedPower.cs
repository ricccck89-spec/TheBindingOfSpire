using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// XII - The Hanged Man?: First Attack card played each turn repeats 1 extra time (per stack) at 50% damage.
/// </summary>
public class TarotHangedManReversedPower : PowerModel
{
	private bool _usedThisTurn;

	private CardModel? _activeAttackCard;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player?.Creature == base.Owner)
		{
			_usedThisTurn = false;
			_activeAttackCard = null;
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_usedThisTurn = false;
		_activeAttackCard = null;
		return Task.CompletedTask;
	}

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
	{
		if (_usedThisTurn || card?.Owner?.Creature != base.Owner || card.Type != CardType.Attack)
		{
			return playCount;
		}
		return playCount + base.Amount;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (!_usedThisTurn
			&& cardPlay?.Card?.Owner?.Creature == base.Owner
			&& cardPlay.Card.Type == CardType.Attack
			&& cardPlay.IsFirstInSeries)
		{
			_usedThisTurn = true;
			_activeAttackCard = cardPlay.Card;
			Flash();
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner || props.HasFlag(ValueProp.Unpowered) || cardSource == null || cardSource != _activeAttackCard)
		{
			return 1m;
		}
		return 0.5m;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_activeAttackCard != null && cardPlay?.Card == _activeAttackCard && cardPlay.IsLastInSeries)
		{
			_activeAttackCard = null;
		}
		return Task.CompletedTask;
	}
}
