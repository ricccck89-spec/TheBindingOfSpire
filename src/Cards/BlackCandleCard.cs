using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Cards;

/// <summary>
/// Exclusive curse card added to the deck when obtaining Black Candle.
/// </summary>
public class BlackCandleCard : CardModel
{
	public override bool CanBeGeneratedByModifiers => false;

	public override bool CanBeGeneratedInCombat => false;

	public override int MaxUpgradeLevel => 0;

	public override IEnumerable<CardKeyword> CanonicalKeywords => new CardKeyword[3]
	{
		CardKeyword.Eternal,
		CardKeyword.Retain,
		CardKeyword.Unplayable
	};

	public override string PortraitPath => "res://BindingOfTheSpire/cards/black_candle_card.png";

	public BlackCandleCard()
		: base(-1, CardType.Curse, CardRarity.Curse, TargetType.None)
	{
	}
}
