using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedFool : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_fool.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(2)
	];

	public ReversedFool()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		CardSelectorPrefs selectorPrefs = new(SelectionScreenPrompt, DynamicVars.Cards.IntValue);
		IEnumerable<CardModel> selectedCards = await CardSelectCmd.FromSimpleGrid(
			context: choiceContext,
			cardsIn: Owner.PlayerCombatState.DrawPile.Cards,
			player: Owner,
			prefs: selectorPrefs);

		foreach (CardModel selectedCard in selectedCards)
		{
			await CardCmd.AutoPlay(choiceContext, selectedCard, null);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Cards.UpgradeValueBy(1m);
	}
}
