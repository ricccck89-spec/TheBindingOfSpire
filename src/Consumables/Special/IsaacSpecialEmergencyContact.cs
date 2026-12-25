using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Special;

/// <summary>
/// Emergency Contact: Stun 1 random enemy (skip its next action); Bosses receive 2 Weak instead.
/// </summary>
public sealed class IsaacSpecialEmergencyContact : IsaacSpecialConsumable
{
	public override string IconFileName => "emergency_contact";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>()
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		if (enemies.Count == 0)
		{
			return false;
		}
		Creature chosen = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(enemies);
		NCombatRoom.Instance?.PlaySplashVfx(chosen, Colors.Crimson);
		if (ConsumableHelpers.IsBossCombat(Owner))
		{
			await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, chosen, base.DynamicVars["WeakPower"].BaseValue, Owner.Creature);
		}
		else
		{
			await CreatureCmd.Stun(chosen);
		}
		return true;
	}
}
