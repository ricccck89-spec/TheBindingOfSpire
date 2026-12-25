using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Soul of Bethany: Next Skill card played this turn triggers 1 extra time (per stack).
/// </summary>
public sealed class SoulOfBethanyPower : PowerModel
{
	private CardModel? _activeSkillCard;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override int ModifyCardPlayCount(CardModel card, Creature? target, int playCount)
	{
		if (base.Amount <= 0 || card?.Owner?.Creature != base.Owner || card.Type != CardType.Skill || card.IsDupe)
		{
			return playCount;
		}
		if (_activeSkillCard != null && _activeSkillCard != card)
		{
			return playCount;
		}
		return playCount + 1;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (base.Amount > 0
			&& _activeSkillCard == null
			&& cardPlay?.Card?.Owner?.Creature == base.Owner
			&& cardPlay.Card.Type == CardType.Skill
			&& !cardPlay.Card.IsDupe
			&& cardPlay.IsFirstInSeries)
		{
			_activeSkillCard = cardPlay.Card;
			Flash();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_activeSkillCard != null && cardPlay?.Card == _activeSkillCard && cardPlay.IsLastInSeries)
		{
			_activeSkillCard = null;
			await PowerCmd.Decrement(this);
		}
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player)
		{
			_activeSkillCard = null;
			await PowerCmd.Remove(this);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_activeSkillCard = null;
		return Task.CompletedTask;
	}
}
