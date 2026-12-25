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
/// XXI - The World: Draw 5 cards and gain 2 Energy.
/// </summary>
public sealed class IsaacTarotWorld : IsaacTarotConsumable
{
	public override int ArcanaNumber => 21;
	public override string TarotId => "the_world";
	public override string IconFileName => "the_world";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(5),
		new EnergyVar(2)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Cyan);
		await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.BaseValue);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		return true;
	}
}
