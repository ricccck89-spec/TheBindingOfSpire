using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Isaac: Shuffle your entire hand into your Draw pile, draw the same number of cards, and gain 2 Energy.
/// </summary>
public sealed class IsaacSoulOfIsaac : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_isaac";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(2)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightSkyBlue);
		List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
		int count = hand.Count;
		if (count > 0)
		{
			await CardPileCmd.Add(hand, PileType.Draw, CardPilePosition.Random);
			await CardPileCmd.Shuffle(choiceContext, Owner);
			await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, count);
		}
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		return true;
	}
}
