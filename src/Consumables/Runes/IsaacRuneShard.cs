using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Rune Shard: Deal 12 damage to ALL enemies and gain 12 Block.
/// </summary>
public sealed class IsaacRuneShard : IsaacRuneConsumable
{
	public override string IconFileName => "rune_shard";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unpowered),
		new BlockVar(12m, ValueProp.Unpowered)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SteelBlue);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		return true;
	}
}
