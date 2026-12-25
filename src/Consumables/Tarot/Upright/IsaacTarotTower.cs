using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XVI - The Tower: Deal 10 damage and apply 2 Vulnerable to ALL enemies.
/// </summary>
public sealed class IsaacTarotTower : IsaacTarotConsumable
{
	public override int ArcanaNumber => 16;
	public override string TarotId => "the_tower";
	public override string IconFileName => "the_tower";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override TargetType TargetType => TargetType.AllEnemies;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(10m, ValueProp.Unpowered),
		new PowerVar<VulnerablePower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Orange);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		decimal vuln = base.DynamicVars["VulnerablePower"].BaseValue;
		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature))
		{
			await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(choiceContext, enemy, vuln, Owner.Creature);
		}
		return true;
	}
}
