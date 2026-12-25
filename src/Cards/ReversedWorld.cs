using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedWorld : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_world.png";

	public ReversedWorld()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<CardModel> cardsToExhaust =
		[
			.. PileType.Draw.GetPile(Owner).Cards,
			.. PileType.Discard.GetPile(Owner).Cards
		];

		if (cardsToExhaust.Count == 0)
		{
			return;
		}

		foreach (CardModel card in cardsToExhaust)
		{
			await CardCmd.Exhaust(choiceContext, card);
		}
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}
