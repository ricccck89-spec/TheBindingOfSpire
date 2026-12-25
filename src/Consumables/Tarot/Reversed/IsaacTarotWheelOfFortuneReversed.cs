using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// X - Wheel of Fortune?: Equal 25% chance to gain 3 Strength, lose 10 HP (non-lethal), gain 50 Gold, or draw 5 cards.
/// </summary>
public sealed class IsaacTarotWheelOfFortuneReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 10;
	public override string TarotId => "wheel_of_fortune_reversed";
	public override string IconFileName => "wheel_of_fortune_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(3m),
		new IntVar("HpLoss", 10),
		new GoldVar(50),
		new CardsVar(5)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkMagenta);
		int roll = ConsumableHelpers.GetDeterministicRng(Owner).NextInt(0, 4);
		switch (roll)
		{
		case 0:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
			break;
		case 1:
			await ConsumableHelpers.LoseHpNonLethalAsync(choiceContext, Owner.Creature, base.DynamicVars["HpLoss"].IntValue);
			break;
		case 2:
			await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
			break;
		default:
			await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.BaseValue);
			break;
		}
		return true;
	}
}
