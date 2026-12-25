using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Enchantments;

namespace BindingOfTheSpire.Cards;

public class ReversedMoon : CardModel
{
	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/reversed_moon.png";

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<Shiv>(),
		.. HoverTipFactory.FromEnchantment<Inky>()
	];

	public ReversedMoon()
		: base(0, CardType.Skill, CardRarity.Token, TargetType.Self)
	{
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int emptyHandSlots = CardPile.MaxCardsInHand - CardPile.GetCards(Owner, PileType.Hand).Count();
		IEnumerable<CardModel> createdShivs = await Shiv.CreateInHand(Owner, emptyHandSlots, CombatState);
		foreach (CardModel shiv in createdShivs)
		{
			CardCmd.Enchant<Inky>(shiv, 1m);
			if (IsUpgraded)
			{
				CardCmd.Upgrade(shiv);
			}
		}
	}
}
