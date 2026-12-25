using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedDeath : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_death.png";

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.SummonStatic)
	];

	public ReversedDeath()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int totalMissingHp = CombatState
			.GetOpponentsOf(Owner.Creature)
			.Sum(opponent => opponent.MaxHp - opponent.CurrentHp);

		if (totalMissingHp == 0)
		{
			return;
		}

		if (CurrentUpgradeLevel > 0)
		{
			totalMissingHp *= 2;
		}

		await OstyCmd.Summon(choiceContext, Owner, totalMissingHp, this);
	}
}
