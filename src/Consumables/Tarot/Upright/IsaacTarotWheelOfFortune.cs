using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// X - Wheel of Fortune: Equal 25% chance to Draw 3, gain 2 Strength, gain 20 Block, or heal 10 HP.
/// </summary>
public sealed class IsaacTarotWheelOfFortune : IsaacTarotConsumable
{
	public override int ArcanaNumber => 10;
	public override string TarotId => "wheel_of_fortune";
	public override string IconFileName => "wheel_of_fortune";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(3),
		new PowerVar<StrengthPower>(2m),
		new BlockVar(20m, ValueProp.Unpowered),
		new HealVar(10m)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Goldenrod);
		int roll = ConsumableHelpers.GetDeterministicRng(Owner).NextInt(0, 4);
		switch (roll)
		{
		case 0:
			await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.BaseValue);
			break;
		case 1:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
			break;
		case 2:
			await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
			break;
		default:
			await ConsumableHelpers.HealAsync(Owner.Creature, base.DynamicVars.Heal.BaseValue);
			break;
		}
		return true;
	}
}
