using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XVIII - The Moon: Add 2 random Colorless cards with Ethereal to your hand.
/// </summary>
public sealed class IsaacTarotMoon : IsaacTarotConsumable
{
	public override int ArcanaNumber => 18;
	public override string TarotId => "the_moon";
	public override string IconFileName => "the_moon";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(2)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightSteelBlue);
		int added = await ConsumableHelpers.GrantRandomColorlessEtherealCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.IntValue);
		return added > 0;
	}
}
