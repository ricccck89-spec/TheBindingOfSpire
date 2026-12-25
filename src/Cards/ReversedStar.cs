using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Cards;

public class ReversedStar : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_star.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(3)
	];

	public ReversedStar()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
		int cardsToDraw = CardPile.MaxCardsInHand - CardPile.GetCards(Owner, PileType.Hand).Count();
		await CardPileCmd.Draw(choiceContext, cardsToDraw, Owner);
		await PowerCmd.Apply<ReversedStarPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, this);
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Energy.UpgradeValueBy(1m);
	}
}
