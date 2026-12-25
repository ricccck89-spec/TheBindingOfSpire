using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedHierophant : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_hierophant.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new CardsVar(2)
	];

	public ReversedHierophant()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<CardModel> ancientCards = ModelDb.AllCards
			.Where(card => card.Rarity == CardRarity.Ancient)
			.TakeRandom(DynamicVars.Cards.IntValue, Owner.RunState.Rng.CombatCardGeneration)
			.ToList();

		foreach (CardModel template in ancientCards)
		{
			CardModel generatedCard = template.ToMutable();
			generatedCard.EnergyCost.AddThisTurnOrUntilPlayed(-1);
			CombatState.AddCard(generatedCard, Owner);
			if (CurrentUpgradeLevel > 0)
			{
				CardCmd.Upgrade(generatedCard);
			}
			await CardPileCmd.AddGeneratedCardToCombat(generatedCard, PileType.Hand, Owner);
		}
	}
}
