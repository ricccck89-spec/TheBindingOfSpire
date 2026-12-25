using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Chaos Card: Instantly kill 1 normal or Elite enemy; against Bosses, deal 50% Max HP true damage (capped at 300).
/// </summary>
public sealed class IsaacCardChaosCard : IsaacStandardCardConsumable
{
	public override string IconFileName => "chaos_card";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override TargetType TargetType => TargetType.AnyEnemy;

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		Creature? chosen = target;
		if (chosen == null || !chosen.IsAlive || !chosen.IsEnemy)
		{
			List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
			if (enemies.Count == 0)
			{
				return false;
			}
			chosen = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(enemies);
		}

		NCombatRoom.Instance?.PlaySplashVfx(chosen, Colors.Magenta);
		if (!ConsumableHelpers.IsBossCombat(Owner))
		{
			await CreatureCmd.Kill(chosen, force: true);
			if (CombatManager.Instance.IsInProgress)
			{
				await CombatManager.Instance.CheckWinCondition();
			}
		}
		else
		{
			decimal trueDmg = Math.Min(300m, Math.Ceiling(chosen.MaxHp * 0.5m));
			await ConsumableHelpers.DamageSingleAsync(
				choiceContext,
				Owner.Creature,
				chosen,
				trueDmg,
				ValueProp.Unblockable | ValueProp.Unpowered);
		}
		return true;
	}
}
