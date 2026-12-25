using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Lilith: Summon 3 support units that each deal 8 damage to a random enemy.
/// </summary>
public sealed class IsaacSoulOfLilith : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_lilith";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_SUMMONSOUND;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(8m, ValueProp.Unpowered),
		new IntVar("Hits", 3)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		DamageVar damage = base.DynamicVars.Damage;
		int hits = base.DynamicVars["Hits"].IntValue;
		int dealt = await ConsumableHelpers.DamageRandomEnemyMultiHitAsync(
			choiceContext,
			Owner,
			hits,
			damage.BaseValue,
			damage.Props,
			Colors.DarkMagenta);
		return dealt > 0;
	}
}
