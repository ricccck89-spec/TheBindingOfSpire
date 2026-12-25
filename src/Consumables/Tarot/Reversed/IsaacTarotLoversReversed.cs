using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// VI - The Lovers?: Lose 10 HP, gain 3 Strength and 3 Vulnerable (fallback for temporary rare relic replication).
/// </summary>
public sealed class IsaacTarotLoversReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 6;
	public override string TarotId => "the_lovers_reversed";
	public override string IconFileName => "the_lovers_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("HpCost", 10),
		new PowerVar<StrengthPower>(3m),
		new PowerVar<VulnerablePower>(3m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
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
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
		await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(choiceContext, Owner.Creature, base.DynamicVars["VulnerablePower"].BaseValue, Owner.Creature);
		return true;
	}
}
