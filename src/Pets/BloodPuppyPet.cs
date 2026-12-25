using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class BloodPuppyPet : AbstractPet
{
	public const int Stage1Hp = 30;
	public const int Stage2Hp = 60;
	public const int Stage3Hp = 90;

	public const int Stage2BloodlustThreshold = 50;
	public const int Stage3BloodlustThreshold = 100;

	public const int Stage1Damage = 8;
	public const int Stage2Damage = 18;
	public const int Stage3Damage = 28;
	public const int Stage2OwnerBiteDamage = 10;
	public const int Stage3OwnerBiteDamage = 16;

	public BloodPuppy? relic;

	private bool _facingPlayer;
	private float _spawnGlobalX = float.MinValue;
	private int _pendingSubdueRewardStage;

	public override int MinInitialHp => Stage1Hp;

	public override int MaxInitialHp => Stage1Hp;

	protected override string VisualsPath => "res://BindingOfTheSpire/pets/blood_puppy_procedural";

	public int CurrentStage { get; private set; } = 1;

	private BloodPuppy? ResolveRelic() =>
		relic ?? Creature?.PetOwner?.Relics.OfType<BloodPuppy>().FirstOrDefault();

	public static int GetStageMaxHp(int stage) => stage switch
	{
		>= 3 => Stage3Hp,
		2 => Stage2Hp,
		_ => Stage1Hp
	};

	public int ComputeTargetStage()
	{
		BloodPuppy? ownerRelic = ResolveRelic();
		int bloodlust = ownerRelic?.Bloodlust ?? 0;
		return bloodlust >= Stage3BloodlustThreshold ? 3 : bloodlust >= Stage2BloodlustThreshold ? 2 : 1;
	}

	public bool TryConsumeSubdueRewardStage(out int stage)
	{
		if (_pendingSubdueRewardStage >= 2)
		{
			stage = _pendingSubdueRewardStage;
			_pendingSubdueRewardStage = 0;
			return true;
		}

		stage = 0;
		return false;
	}

	public void ResetToStageOne()
	{
		if (CurrentStage >= 2)
		{
			_pendingSubdueRewardStage = CurrentStage;
		}

		_facingPlayer = false;
		CurrentStage = 1;
		ResolveRelic()?.ResetBloodlust();
		Creature.SetMaxHpInternal(Stage1Hp);
		SetNextStageMove();
		PlayStageIdle();
		ApplyFacingAndWarningVisual();
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();

		NCreature? petNode = GetCreatureNodeOrNull();
		if (Creature.PetOwner != null && NCombatRoom.Instance != null && petNode != null)
		{
			NCreature? ownerNode = NCombatRoom.Instance.GetCreatureNode(Creature.PetOwner.Creature);
			if (ownerNode != null && GodotObject.IsInstanceValid(ownerNode))
			{
				petNode.Position = new Vector2(ownerNode.Position.X + 192f, ownerNode.Position.Y + 32f);
			}
			_spawnGlobalX = petNode.GlobalPosition.X;
		}

		BloodPuppy? ownerRelic = ResolveRelic();
		CurrentStage = ComputeTargetStage();
		int stageMaxHp = GetStageMaxHp(CurrentStage);
		Creature.SetMaxHpInternal(stageMaxHp);

		int startHp = CurrentStage == 1
			? Stage1Hp
			: ownerRelic is { CurrentHp: > 0 }
				? Math.Clamp(ownerRelic.CurrentHp, 1, stageMaxHp)
				: stageMaxHp;
		Creature.SetCurrentHpInternal(startHp);
		_facingPlayer = false;

		SetNextStageMove();
		PlayStageIdle();
		ApplyFacingAndWarningVisual();

		await PowerCmd.Apply<BloodPuppyPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
		await RefreshVisualsAndIntentAsync();
	}

	public override async Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		BloodPuppy? ownerRelic = ResolveRelic();
		if (ownerRelic != null)
		{
			await ownerRelic.CheckAndGrantPendingSubdueRewardAsync(this);
		}

		await SyncStageFromBloodlustAsync();

		if (side != CombatSide.Player)
		{
			await base.BeforeSideTurnStart(choiceContext, side, participants, combatState);
			return;
		}

		await RefreshVisualsAndIntentAsync();
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		BloodPuppy? ownerRelic = ResolveRelic();
		if (ownerRelic != null)
		{
			ownerRelic.CurrentHp = Math.Clamp(Creature.CurrentHp, 1, GetStageMaxHp(CurrentStage));
		}
		return Task.CompletedTask;
	}

	public async Task SyncStageFromBloodlustAsync()
	{
		if (Creature.IsDead)
		{
			return;
		}

		int targetStage = ComputeTargetStage();
		if (targetStage <= CurrentStage)
		{
			return;
		}

		CurrentStage = targetStage;
		int newMaxHp = GetStageMaxHp(CurrentStage);
		Creature.SetMaxHpInternal(newMaxHp);
		await CreatureCmd.SetCurrentHp(Creature, newMaxHp);

		if (ResolveRelic() is { } ownerRelic)
		{
			ownerRelic.CurrentHp = newMaxHp;
			ownerRelic.Flash();
		}

		await RefreshVisualsAndIntentAsync();
	}

	public async Task RefreshVisualsAndIntentAsync()
	{
		SetNextStageMove();
		PlayStageIdle();
		ApplyFacingAndWarningVisual();

		NCreature? creatureNode = GetCreatureNodeOrNull();
		if (creatureNode != null)
		{
			await creatureNode.UpdateIntent(Creature.CombatState.HittableEnemies);
			await RevealCreatureIntentsAsync(creatureNode);
		}
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState stageMove = BuildStageMove(CurrentStage, _facingPlayer);
		return new MonsterMoveStateMachine([stageMove], stageMove);
	}

	private MoveState BuildStageMove(int stage, bool willBiteOwner)
	{
		List<AbstractIntent> intents =
		[
			new SingleAttackIntent(GetStageEnemyDamage(stage))
		];

		if (stage >= 2 && willBiteOwner)
		{
			// Advance warning intent on turns when the enraged puppy will turn back and bite its owner
			intents.Add(new DebuffIntent(strong: true));
		}

		MoveState moveState = new MoveState("BLOOD_PUPPY_MOVE", DoMove, intents.ToArray());
		moveState.FollowUpState = moveState;
		return moveState;
	}

	private void SetNextStageMove()
	{
		MoveState moveState = BuildStageMove(CurrentStage, _facingPlayer);
		MoveStateMachine.ForceCurrentState(moveState);
		AccessTools.PropertySetter(typeof(MonsterModel), "NextMove").Invoke(this, [moveState]);
	}

	private static int GetStageEnemyDamage(int stage) => stage switch
	{
		>= 3 => Stage3Damage,
		2 => Stage2Damage,
		_ => Stage1Damage
	};

	private static int GetStageOwnerBiteDamage(int stage) => stage switch
	{
		>= 3 => Stage3OwnerBiteDamage,
		2 => Stage2OwnerBiteDamage,
		_ => 0
	};

	private async Task DoMove(IReadOnlyList<Creature> unused)
	{
		if (Creature.PetOwner == null || Creature.IsDead)
		{
			return;
		}

		await SyncStageFromBloodlustAsync();

		if (CurrentStage == 1)
		{
			PlayStageIdle();
			await BiteMove();
		}
		else
		{
			await DashMove();
			_facingPlayer = !_facingPlayer;
			ApplyFacingAndWarningVisual();
		}
	}

	private async Task BiteMove()
	{
		List<Creature> aliveEnemies = CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		Rng? targetRng = Creature.PetOwner?.RunState?.Rng?.CombatTargets;
		Creature victim = targetRng != null ? targetRng.NextItem(aliveEnemies) : aliveEnemies[0];

		AttackCommand command = CreatePetAttack(Stage1Damage);
		command.Targeting(victim);
		command.WithHitFx("vfx/vfx_bite");
		await command.Execute(new ThrowingPlayerChoiceContext());

		BloodPuppy? ownerRelic = ResolveRelic();
		if (ownerRelic != null)
		{
			await ownerRelic.AddBloodlustAsync(BloodPuppy.BiteBloodlustGain);
		}
	}

	private async Task DashMove()
	{
		Creature ownerCreature = Creature.PetOwner!.Creature;
		int enemyDamage = GetStageEnemyDamage(CurrentStage);
		int ownerBiteDamage = GetStageOwnerBiteDamage(CurrentStage);
		bool isStage3 = CurrentStage >= 3;
		bool biteOwnerThisTurn = _facingPlayer;

		if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
		{
			NCreature? node = GetCreatureNodeOrNull();
			if (node != null && NCombatRoom.Instance != null)
			{
				AnimationPlayer? animator = node.Visuals?.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
				animator?.Play(isStage3 ? "rush_3" : "rush_2");
				AudioPlaybackService.Instance?.PlaySound(
					isStage3
						? AudioClipIds.RELIC_BLOOD_PUPPY_RUSH_3
						: AudioClipIds.RELIC_BLOOD_PUPPY_RUSH_2,
					0.8f);

				float targetX = biteOwnerThisTurn
					? (_spawnGlobalX > float.MinValue ? _spawnGlobalX : node.GlobalPosition.X)
					: NCombatRoom.Instance.GetViewport().GetVisibleRect().Size.X * 0.9f;
				Tween dashTween = NCombatRoom.Instance
					.CreateTween()
					.SetEase(Tween.EaseType.In)
					.SetTrans(Tween.TransitionType.Expo);
				dashTween.TweenProperty(node, "global_position:x", targetX, 0.5);
				await dashTween.AwaitFinished(NCombatRoom.Instance);
			}
		}

		if (isStage3)
		{
			foreach (Creature enemy in CombatState.HittableEnemies.Where(e => e.IsAlive && e.Block > 0).ToList())
			{
				await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), enemy, enemy.Block, Creature);
			}
		}

		List<Creature> aliveEnemies = CombatState.HittableEnemies.Where(e => e.IsAlive).ToList();
		if (aliveEnemies.Count > 0)
		{
			AttackCommand command = CreatePetAttack(enemyDamage);
			command.TargetingAllOpponents(CombatState);
			command.WithHitFx("vfx/vfx_bite");
			await command.Execute(new ThrowingPlayerChoiceContext());
		}

		// Only bite its own owner (never multiplayer teammates!)
		if (biteOwnerThisTurn && ownerCreature.IsAlive && ownerBiteDamage > 0)
		{
			VfxCmd.PlayOnCreatureCenter(ownerCreature, "vfx/vfx_bite");
			await CreatureCmd.Damage(
				new ThrowingPlayerChoiceContext(),
				ownerCreature,
				ownerBiteDamage,
				ValueProp.Move,
				Creature);
		}

		PlayStageIdle();

		BloodPuppy? ownerRelic = ResolveRelic();
		if (ownerRelic != null)
		{
			await ownerRelic.AddBloodlustAsync(BloodPuppy.BiteBloodlustGain);
		}
	}

	private NCreature? GetCreatureNodeOrNull()
	{
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
		return node != null && GodotObject.IsInstanceValid(node) ? node : null;
	}

	private void PlayStageIdle()
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		try
		{
			AnimationPlayer? animator = GetCreatureNodeOrNull()?.Visuals?.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
			if (animator == null)
			{
				return;
			}

			string idleAnimation = CurrentStage switch
			{
				>= 3 => "idle_3",
				2 => "idle_2",
				_ => "idle_1"
			};
			if (animator.HasAnimation(idleAnimation))
			{
				animator.Play(idleAnimation);
			}
		}
		catch
		{
		}
	}

	private void ApplyFacingAndWarningVisual()
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		try
		{
			Sprite2D? sprite = GetCreatureNodeOrNull()?.Visuals?.GetNodeOrNull<Sprite2D>("%Visuals")
				?? GetCreatureNodeOrNull()?.Visuals?.GetNodeOrNull<Sprite2D>("Visuals");
			if (sprite == null || !GodotObject.IsInstanceValid(sprite))
			{
				return;
			}

			bool warning = CurrentStage >= 2 && _facingPlayer;
			sprite.FlipH = warning;
			sprite.Modulate = warning
				? new Color(1.0f, 0.52f, 0.52f, 1.0f)
				: Colors.White;
		}
		catch
		{
		}
	}
}
