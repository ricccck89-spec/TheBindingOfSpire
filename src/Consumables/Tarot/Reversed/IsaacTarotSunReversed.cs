using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XIX - The Sun?: Heal 15 HP, gain 30 Block, and deal 10 damage to ALL enemies.
/// </summary>
public sealed class IsaacTarotSunReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 19;
	public override string TarotId => "the_sun_reversed";
	public override string IconFileName => "the_sun_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override TargetType TargetType => TargetType.AllEnemies;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new HealVar(15m),
		new BlockVar(30m, ValueProp.Unpowered),
		new DamageVar(10m, ValueProp.Unpowered)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.Static(StaticHoverTip.Block)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
		await ConsumableHelpers.HealAsync(Owner.Creature, base.DynamicVars.Heal.BaseValue);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		return true;
	}
}
