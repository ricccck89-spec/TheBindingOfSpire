using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

public class ReversedWheelOfFortune : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords =>
	[
		CardKeyword.Ethereal,
		CardKeyword.Exhaust
	];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_wheel_of_fortune.png";

	public ReversedWheelOfFortune()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		List<CardModel> allCombatCards =
		[
			.. PileType.Draw.GetPile(Owner).Cards,
			.. PileType.Hand.GetPile(Owner).Cards,
			.. PileType.Discard.GetPile(Owner).Cards,
			.. PileType.Exhaust.GetPile(Owner).Cards
		];

		if (allCombatCards.Count == 0)
		{
			return;
		}

		foreach (CardModel card in allCombatCards)
		{
			CardRarity targetRarity = card.Rarity is CardRarity.Status or CardRarity.Curse
				? CardRarity.Rare
				: card.Rarity;

			CardModel? template = ModelDb.AllCards
				.Where(candidate => candidate.Rarity == targetRarity)
				.TakeRandom(1, Owner.RunState.Rng.CombatCardGeneration)
				.FirstOrDefault();
			if (template == null)
			{
				continue;
			}

			CardModel replacement = template.ToMutable();
			CombatState.AddCard(replacement, Owner);
			if (card.CurrentUpgradeLevel > 0 || CurrentUpgradeLevel > 0)
			{
				CardCmd.Upgrade(replacement);
			}
			await CardCmd.Transform(card, replacement);
		}
	}
}
