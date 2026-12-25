using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of the Forgotten: Deal 20 damage to a random enemy 3 times and gain 15 Block.
/// </summary>
public sealed class IsaacSoulOfTheForgotten : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_forgotten";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(20m, ValueProp.Unpowered),
		new IntVar("Hits", 3),
		new BlockVar(15m, ValueProp.Unpowered)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		DamageVar damage = base.DynamicVars.Damage;
		int hits = base.DynamicVars["Hits"].IntValue;
		await ConsumableHelpers.DamageRandomEnemyMultiHitAsync(
			choiceContext,
			Owner,
			hits,
			damage.BaseValue,
			damage.Props,
			Colors.Ivory);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		return true;
	}
}
