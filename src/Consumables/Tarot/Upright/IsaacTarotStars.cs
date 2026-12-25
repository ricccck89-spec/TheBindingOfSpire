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
/// XVII - The Stars: Draw 3 cards and gain 1 Energy.
/// </summary>
public sealed class IsaacTarotStars : IsaacTarotConsumable
{
	public override int ArcanaNumber => 17;
	public override string TarotId => "the_stars";
	public override string IconFileName => "the_stars";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(3),
		new EnergyVar(1)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DeepSkyBlue);
		await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.BaseValue);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		return true;
	}
}
