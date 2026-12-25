using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XIV - Temperance: Lose 10 HP, gain 40 Block and 20 Gold. Unusable if HP <= 10.
/// </summary>
public sealed class IsaacTarotTemperance : IsaacTarotConsumable
{
	public override int ArcanaNumber => 14;
	public override string TarotId => "temperance";
	public override string IconFileName => "temperance";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("HpCost", 10),
		new BlockVar(40m, ValueProp.Unpowered),
		new GoldVar(20)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.Static(StaticHoverTip.Block)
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
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Crimson);
		await ConsumableHelpers.LoseHpExactAsync(choiceContext, Owner.Creature, cost);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		return true;
	}
}
