using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Azazel: Deal 35 damage and apply 3 Vulnerable to ALL enemies.
/// </summary>
public sealed class IsaacSoulOfAzazel : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_azazel";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override string? EmbeddedUseSfx => AudioClipIds.SOUL_STONE_USE;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(35m, ValueProp.Unpowered),
		new PowerVar<VulnerablePower>(3m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkRed);
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.BABY_BRIM_1, 0.7f);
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
