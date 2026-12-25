using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Pets;

public class BabyPlumPet : AbstractPet
{
	public const int InitialHp = 35;
	private const int SpinDmg = 3;
	private const int BaseSpinHits = 4;
	private const int MaxSpinHits = 8;
	private const int SlamDmg = 10;
	private const int SlamWeak = 1;
	private const int PartingGiftHeal = 3;
	private const int PartingGiftDraw = 1;

	private int _cardsPlayedTurnOne;

	public override int MinInitialHp => InitialHp;
	public override int MaxInitialHp => InitialHp;
	public override float DeathAnimLengthOverride => 1.9f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool IsInteractable => true;
	protected override string VisualsPath => "res://BindingOfTheSpire/pets/baby_plum_procedural";

	private int ComputeSpinHits() => Math.Min(MaxSpinHits, BaseSpinHits + _cardsPlayedTurnOne / 2);

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState spin = new(
			"TURN_AROUND_MOVE",
			ExecuteSpinSprayAsync,
			new MultiAttackIntent(SpinDmg, ComputeSpinHits));
		MoveState slamAndLeave = new(
			"BASH_AND_LEAVE_MOVE",
			ExecuteSlamAndLeaveAsync,
			new SingleAttackIntent(SlamDmg),
			new DebuffIntent(),
			new EscapeIntent());

		spin.FollowUpState = slamAndLeave;
		slamAndLeave.FollowUpState = slamAndLeave;

		return new MonsterMoveStateMachine([spin, slamAndLeave], spin);
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();
		Creature.Died += HandlePetDefeat;

		NCreature? creatureNode = NCombatRoom.Instance?.GetCreatureNode(Creature);
		PlumVisualNode? view = creatureNode?.Visuals?.GetNodeOrNull<PlumVisualNode>("%Visuals");
		if (view != null && GodotObject.IsInstanceValid(view))
		{
			view.SetPet(on: true);
			PlumSpriteActor? actor = view.GetNodeOrNull<PlumSpriteActor>("Control");
			actor?.AnimationPlayer?.Play("Descend");
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (Creature == null || !Creature.IsAlive || NextMove?.Id != "TURN_AROUND_MOVE")
		{
			return;
		}

		Player? owner = Creature.PetOwner;
		if (owner != null)
		{
			if (cardPlay?.Card?.Owner != owner)
			{
				return;
			}
		}
		else if (cardPlay?.Card?.Owner?.Creature?.Side != CombatSide.Player)
		{
			return;
		}

		int previousHits = ComputeSpinHits();
		_cardsPlayedTurnOne++;
		if (ComputeSpinHits() > previousHits)
		{
			NCreature? creatureNode = NCombatRoom.Instance?.GetCreatureNode(Creature);
			if (creatureNode != null && GodotObject.IsInstanceValid(creatureNode))
			{
				await creatureNode.UpdateIntent(GetTargets());
			}
		}
	}

	private PlumSpriteActor? ResolveActor()
	{
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
		return node?.Visuals?.GetNodeOrNull<Node2D>("%Visuals")?.GetNodeOrNull<PlumSpriteActor>("Control");
	}

	private void HandlePetDefeat(Creature _)
	{
		ResolveActor()?.AnimationPlayer?.Play("Death");
		Creature.Died -= HandlePetDefeat;
	}

	private async Task ExecuteSpinSprayAsync(IReadOnlyList<Creature> targets)
	{
		if (targets.Count == 0)
		{
			return;
		}

		int hits = ComputeSpinHits();
		PlumSpriteActor? actor = ResolveActor();
		if (actor != null && GodotObject.IsInstanceValid(actor))
		{
			actor.ResetCompletionSource();
			actor.AnimationPlayer.Play("Attack1");
			await actor.WaitUntilSpecificEventTriggered("Shoot");
		}

		AttackCommand cmd = CreatePetAttack(SpinDmg);
		cmd.WithHitCount(hits).TargetingAllOpponents(CombatState);
		await cmd.Execute(new ThrowingPlayerChoiceContext());
	}

	private async Task ExecuteSlamAndLeaveAsync(IReadOnlyList<Creature> targets)
	{
		PlumSpriteActor? actor = ResolveActor();
		if (targets.Count > 0)
		{
			if (actor != null && GodotObject.IsInstanceValid(actor))
			{
				actor.ResetCompletionSource();
				actor.AnimationPlayer.Play("Attack2");
				await actor.WaitUntilSpecificEventTriggered("Shoot");
			}

			AttackCommand cmd = CreatePetAttack(SlamDmg);
			cmd.TargetingAllOpponents(CombatState);
			await cmd.Execute(new ThrowingPlayerChoiceContext());

			await PowerCmd.Apply<WeakPower>(
				new ThrowingPlayerChoiceContext(),
				Creature.CombatState.HittableEnemies,
				SlamWeak,
				Creature,
				null);
		}

		NCombatRoom.Instance?.GetCreatureNode(Creature)?.SetIsInteractable(on: false, changeVisibilityImmediately: false);

		if (actor != null && GodotObject.IsInstanceValid(actor))
		{
			actor.ResetCompletionSource();
			actor.AnimationPlayer.Play("Leave");
			await actor.WaitUntilSpecificEventTriggered("End", 2.5f);
		}

		Creature.Died -= HandlePetDefeat;
		await CreatureCmd.Escape(Creature);

		// Plum's Parting Gift: heal owner 3 HP and queue +1 draw next turn
		Player? owner = Creature.PetOwner;
		if (owner?.Creature != null && owner.Creature.IsAlive)
		{
			await CreatureCmd.Heal(owner.Creature, PartingGiftHeal);
			PlumFlute.QueuePartingGiftDraw(owner, PartingGiftDraw);
		}
	}
}
