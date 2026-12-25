using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedDevil : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_devil.png";

	public ReversedDevil()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<CardModel> handCards = PileType.Hand.GetPile(Owner).Cards.ToList();
		if (handCards.Count == 0)
		{
			return;
		}

		await CardCmd.Discard(choiceContext, handCards);

		CardSelectorPrefs selectorPrefs = new(SelectionScreenPrompt, handCards.Count);
		List<CardModel> selectedCards = (await CardSelectCmd.FromSimpleGrid(
			context: choiceContext,
			cardsIn: Owner.PlayerCombatState.ExhaustPile.Cards,
			player: Owner,
			prefs: selectorPrefs)).ToList();

		if (CurrentUpgradeLevel > 0)
		{
			foreach (CardModel selectedCard in selectedCards)
			{
				if (selectedCard.IsUpgradable)
				{
					CardCmd.Upgrade(selectedCard);
				}
			}
		}

		await CardPileCmd.Add(selectedCards, Owner.PlayerCombatState.Hand);
	}
}
