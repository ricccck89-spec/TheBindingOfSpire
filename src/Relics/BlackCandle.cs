using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Black Candle: adds an Eternal/Retain/Unplayable Black Candle curse on pickup,
/// removes all other curses from the deck, and prevents gaining future curses.
/// </summary>
public class BlackCandle : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override bool HasUponPickupEffect => true;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => HoverTipFactory.FromCardWithCardHoverTips<BlackCandleCard>();

	public override async Task AfterObtained()
	{
		if (base.Owner == null)
		{
			return;
		}
		List<CardModel> cursesToRemove = base.Owner.Deck.Cards
			.Where((CardModel c) => c.Type == CardType.Curse && c is not BlackCandleCard)
			.ToList();
		await CardPileCmd.AddCurseToDeck<BlackCandleCard>(base.Owner);
		if (cursesToRemove.Count > 0)
		{
			await Cmd.Wait(0.5f);
			Flash();
			await CardPileCmd.RemoveFromDeck(cursesToRemove);
		}
	}

	public override bool ShouldAddToDeck(CardModel card)
	{
		if (card.Owner != base.Owner)
		{
			return true;
		}
		return card.Type != CardType.Curse || card is BlackCandleCard;
	}

	public override Task AfterAddToDeckPrevented(CardModel card)
	{
		Flash();
		return Task.CompletedTask;
	}

	public override async Task AfterCardGeneratedForCombat(CardModel card, Player? creator)
	{
		// Fallback guard for curses generated directly into combat piles instead of the deck.
		if (card.Owner == base.Owner && card.Type == CardType.Curse && card is not BlackCandleCard && card.Pile != null && card.Pile.IsCombatPile)
		{
			Flash();
			await CardPileCmd.RemoveFromCombat(card, skipVisuals: true);
		}
	}
}
