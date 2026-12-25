using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Pets;

public abstract class AbstractPet : MonsterModel
{
	public override IEnumerable<string> AssetPaths => [];

	protected IEnumerable<Creature> GetTargets() =>
		Creature.PetOwner == null
			? Creature.CombatState.Players.Select(player => player.Creature)
			: Creature.CombatState.HittableEnemies;

	protected static Task RevealCreatureIntentsAsync(NCreature creatureNode)
	{
		object? result = AccessTools.Method(typeof(NCreature), "RevealIntents", Type.EmptyTypes)
			?.Invoke(creatureNode, []);
		return result as Task ?? Task.CompletedTask;
	}

	protected AttackCommand CreatePetAttack(decimal damage)
	{
		AttackCommand command = DamageCmd.Attack(damage);
		AccessTools.PropertySetter(typeof(AttackCommand), "Attacker")?.Invoke(command, [Creature]);
		return command;
	}

	public override async Task AfterAddedToRoom()
	{
		Log.Info($"{GetType().Name} is being added to room.");

		MonsterMoveStateMachine moveStateMachine = GenerateMoveStateMachine();
		MonsterState initialState = (MonsterState)AccessTools.Field(typeof(MonsterMoveStateMachine), "_initialState")
			.GetValue(moveStateMachine)!;

		while (!initialState.IsMove)
		{
			initialState = moveStateMachine.RollMove(
				GetTargets(),
				Creature,
				Creature.CombatState.RunState.Rng.MonsterAi);
		}

		AccessTools.PropertySetter(typeof(MonsterModel), "NextMove").Invoke(this, [initialState]);
		MoveStateMachine.ForceCurrentState(initialState);

		NCreature? creatureNode = NCombatRoom.Instance?.GetCreatureNode(Creature);
		if (creatureNode != null)
		{
			await creatureNode.UpdateIntent(GetTargets());
			await RevealCreatureIntentsAsync(creatureNode);
		}

		if (NCombatRoom.Instance != null)
		{
			Player? localPlayer = LocalContext.GetMe(Creature.CombatState);
			foreach (NCreature node in NCombatRoom.Instance.CreatureNodes)
			{
				if (!node.Entity.IsPlayer && node.Entity.PetOwner == localPlayer)
				{
					node.SetIsInteractable(on: true, changeVisibilityImmediately: false);
				}
			}
		}
	}

	public override async Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side == CombatSide.Enemy)
		{
			await PerformMove();
			return;
		}

		RollMove(GetTargets());

		NCreature? creatureNode = NCombatRoom.Instance?.GetCreatureNode(Creature);
		if (creatureNode == null)
		{
			return;
		}

		await creatureNode.UpdateIntent(GetTargets());
		await RevealCreatureIntentsAsync(creatureNode);
	}

	public new async Task PerformMove()
	{
		ICombatState combatState = CombatState;
		await Cmd.CustomScaledWait(0.1f, 0.2f);

		AccessTools.Field(typeof(MonsterModel), "_isPerformingMove").SetValue(this, true);

		MoveState move = NextMove;
		List<Creature> targets = GetTargets().ToList();
		Log.Info($"Monster {Id.Entry} performing move {move.Id}");

		await move.PerformMove(targets);
		MoveStateMachine?.OnMovePerformed(move);
		CombatManager.Instance.History.MonsterPerformedMove(combatState, this, move, targets);

		AccessTools.Field(typeof(MonsterModel), "_isPerformingMove").SetValue(this, false);

		if (Creature.IsDead && Hook.ShouldCreatureBeRemovedFromCombatAfterDeath(combatState, Creature))
		{
			combatState.RemoveCreature(Creature);
		}

		await Cmd.CustomScaledWait(0.1f, 0.4f);
	}
}
