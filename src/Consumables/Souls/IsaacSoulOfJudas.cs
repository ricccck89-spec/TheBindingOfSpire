using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Judas: Deal 50 damage to the highest-HP enemy. If this kills it, take an extra turn.
/// </summary>
public sealed class IsaacSoulOfJudas : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_judas";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(50m, ValueProp.Unpowered),
		new PowerVar<SoulOfJudasExtraTurnPower>(1m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<SoulOfJudasExtraTurnPower>()
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		Creature? chosen = ConsumableHelpers.GetHighestHpEnemy(Owner.Creature);
		if (chosen == null)
		{
			return false;
		}
		NCombatRoom.Instance?.PlaySplashVfx(chosen, Colors.DarkRed);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageSingleAsync(choiceContext, Owner.Creature, chosen, damage.BaseValue, damage.Props);
		if (!chosen.IsAlive && CombatManager.Instance.IsInProgress && Owner.Creature.IsAlive)
		{
			await ConsumableHelpers.ApplyPowerAsync<SoulOfJudasExtraTurnPower>(
				choiceContext,
				Owner.Creature,
				base.DynamicVars["SoulOfJudasExtraTurnPower"].BaseValue,
				Owner.Creature);
		}
		return true;
	}
}
