using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedHermit : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_hermit.png";

	public ReversedHermit()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		static bool IsStatusOrCurse(CardModel card) => card.Type is CardType.Status or CardType.Curse;

		List<CardModel> cardsToExhaust =
		[
			.. PileType.Draw.GetPile(Owner).Cards.Where(IsStatusOrCurse),
			.. PileType.Hand.GetPile(Owner).Cards.Where(IsStatusOrCurse),
			.. PileType.Discard.GetPile(Owner).Cards.Where(IsStatusOrCurse)
		];

		if (cardsToExhaust.Count == 0)
		{
			return;
		}

		foreach (CardModel card in cardsToExhaust)
		{
			await CardCmd.Exhaust(choiceContext, card);
		}

		await CardPileCmd.Draw(choiceContext, cardsToExhaust.Count, Owner);
	}

	protected override void OnUpgrade()
	{
		AddKeyword(CardKeyword.Retain);
	}
}
