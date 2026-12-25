using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables.Pills;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// R U a Wizard?: For N turns, your attacks randomly choose a living enemy target.
/// </summary>
public sealed class PillWizardPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.Attacker != base.Owner
			|| command.ModelSource is not CardModel card
			|| card.Type != CardType.Attack
			|| (!command.IsSingleTargeted && !command.IsRandomlyTargeted))
		{
			return Task.CompletedTask;
		}
		ICombatState? combatState = base.Owner?.CombatState;
		if (combatState == null)
		{
			return Task.CompletedTask;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return Task.CompletedTask;
		}
		int idx = PillSystemManager.NextDeterministicInt(enemies.Count);
		Creature chosen = enemies[idx];
		AccessTools.Field(typeof(AttackCommand), "_singleTarget")?.SetValue(command, chosen);
		if (command.IsRandomlyTargeted)
		{
			AccessTools.PropertySetter(typeof(AttackCommand), "IsRandomlyTargeted")?.Invoke(command, new object[] { false });
			AccessTools.Field(typeof(AttackCommand), "_combatState")?.SetValue(command, null);
			AccessTools.PropertySetter(typeof(AttackCommand), "TargetSide")?.Invoke(command, new object[] { chosen.Side });
		}
		Flash();
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			await PowerCmd.Decrement(this);
		}
	}
}
