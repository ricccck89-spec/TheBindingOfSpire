using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// 2 of Spades: Draw 2 cards (fallback for no key resource in STS2).
/// </summary>
public sealed class IsaacCardTwoOfSpades : IsaacStandardCardConsumable
{
	public override string IconFileName => "two_of_spades";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new CardsVar(2) };

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SlateBlue);
		await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.BaseValue);
		return true;
	}
}
