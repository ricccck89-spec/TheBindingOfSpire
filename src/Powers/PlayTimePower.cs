using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Powers;

public class PlayTimePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("DisplayAmount", 6m)
	];

	public override int DisplayAmount => Math.Max(DynamicVars["DisplayAmount"].IntValue, 0);

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			DynamicVars["DisplayAmount"].BaseValue--;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult damageResult,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target == Owner && damageResult.UnblockedDamage > 0 && !props.HasFlag(ValueProp.Unpowered) && dealer is { IsPlayer: true })
		{
			DynamicVars["DisplayAmount"].BaseValue = 6m;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != Owner.Side && DynamicVars["DisplayAmount"].BaseValue <= 0m)
		{
			Owner.Monster.SetMoveImmediate(new MoveState("ESCAPE_MOVE", EscapeMove, new EscapeIntent()));
		}
		return Task.CompletedTask;
	}

	private async Task EscapeMove(IReadOnlyList<Creature> targets)
	{
		NCreature creatureNode = NCombatRoom.Instance.GetCreatureNode(Owner);
		creatureNode.SetIsInteractable(on: false, changeVisibilityImmediately: false);

		Node2D visuals = creatureNode.Visuals.GetNode<Node2D>("%Visuals");
		PlumSpriteActor anm2Actor = visuals.GetNode<PlumSpriteActor>("Control");
		anm2Actor.ResetCompletionSource();
		anm2Actor.AnimationPlayer.Play("Leave");
		await anm2Actor.WaitUntilSpecificEventTriggered("End", 2.5f);

		await CreatureCmd.Escape(Owner);

		RunState runState = RunManager.Instance.DebugOnlyGetState();
		if (runState.CurrentRoom is not CombatRoom combatRoom)
		{
			return;
		}

		foreach (Player player in runState.Players)
		{
			combatRoom.AddExtraReward(player, new RelicReward(ModelDb.Relic<PlumFlute>().ToMutable(), player));
		}
	}
}
