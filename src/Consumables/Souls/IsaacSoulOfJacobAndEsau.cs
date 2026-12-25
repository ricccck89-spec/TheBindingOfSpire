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
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Jacob and Esau: Dual-character strike &amp; guard:
/// Esau deals 2x20 damage and grants +2 Strength; Jacob grants +20 Block and +2 Dexterity.
/// </summary>
public sealed class IsaacSoulOfJacobAndEsau : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_jacob";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Hits", 2),
		new DamageVar(20m, ValueProp.Unpowered),
		new BlockVar(20m, ValueProp.Unpowered),
		new PowerVar<StrengthPower>(2m),
		new PowerVar<DexterityPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Peru);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageRandomEnemyMultiHitAsync(
			choiceContext,
			Owner,
			base.DynamicVars["Hits"].IntValue,
			damage.BaseValue,
			damage.Props,
			Colors.IndianRed);
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, Owner.Creature);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, base.DynamicVars["DexterityPower"].BaseValue, Owner.Creature);
		return true;
	}
}
