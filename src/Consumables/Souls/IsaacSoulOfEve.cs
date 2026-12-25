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

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Eve: Lose 10 HP (requires HP > 10), gain 4 Strength and 2 Dexterity for 2 turns.
/// </summary>
public sealed class IsaacSoulOfEve : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_eve";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("HpCost", 10),
		new PowerVar<StrengthPower>(4m),
		new PowerVar<DexterityPower>(2m),
		new IntVar("Turns", 2)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

	protected override bool CanUseAdditionalCheck()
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
		await ConsumableHelpers.ApplyTemporaryStatsAsync(
			choiceContext,
			Owner.Creature,
			base.DynamicVars["Turns"].IntValue,
			base.DynamicVars.Strength.IntValue,
			base.DynamicVars.Dexterity.IntValue);
		return true;
	}
}
