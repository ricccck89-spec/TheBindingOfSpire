using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XIX - The Sun: Heal 25 HP and deal 20 damage to ALL enemies.
/// </summary>
public sealed class IsaacTarotSun : IsaacTarotConsumable
{
	public override int ArcanaNumber => 19;
	public override string TarotId => "the_sun";
	public override string IconFileName => "the_sun";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override TargetType TargetType => TargetType.AllEnemies;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new HealVar(25m),
		new DamageVar(20m, ValueProp.Unpowered)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		await RelicPresentationHelper.PlayTheSunOverlayAsync();
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
		await ConsumableHelpers.HealAsync(Owner.Creature, base.DynamicVars.Heal.BaseValue);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		return true;
	}
}
