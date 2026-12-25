using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XIV - Temperance?: Lose 20 HP and gain 100 Gold. Unusable if HP <= 20.
/// </summary>
public sealed class IsaacTarotTemperanceReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 14;
	public override string TarotId => "temperance_reversed";
	public override string IconFileName => "temperance_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("HpCost", 20),
		new GoldVar(100)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return Owner.Creature.CurrentHp > base.DynamicVars["HpCost"].IntValue;
	}

	protected override bool CanExecute(PlayerChoiceContext choiceContext, Creature? target)
	{
		return Owner.Creature.CurrentHp > base.DynamicVars["HpCost"].IntValue;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		int cost = base.DynamicVars["HpCost"].IntValue;
		if (Owner.Creature.CurrentHp <= cost)
		{
			return false;
		}
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkRed);
		await ConsumableHelpers.LoseHpExactAsync(choiceContext, Owner.Creature, cost);
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		return true;
	}
}
