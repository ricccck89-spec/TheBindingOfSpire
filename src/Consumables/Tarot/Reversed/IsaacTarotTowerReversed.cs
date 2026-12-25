using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XVI - The Tower?: Deal 20 damage to ALL enemies and 5 damage to yourself.
/// </summary>
public sealed class IsaacTarotTowerReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 16;
	public override string TarotId => "the_tower_reversed";
	public override string IconFileName => "the_tower_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override TargetType TargetType => TargetType.AllEnemies;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(20m, ValueProp.Unpowered),
		new IntVar("SelfDamage", 5)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.OrangeRed);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		await ConsumableHelpers.DamageSingleAsync(choiceContext, Owner.Creature, Owner.Creature, base.DynamicVars["SelfDamage"].BaseValue, ValueProp.Unpowered);
		return true;
	}
}
