using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Bindings.MegaSpine;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class Fly : AbstractPet
{
	private const int DeathBlowDamage = 10;
	private const int GuppyFlyBonusDamage = 2;
	private const int RottenBabyBonusPoison = 2;
	private const double OrbitRadius = 240.0;
	private const double OrbitAngleStep = Math.PI / 10.0;

	private int EffectiveDeathBlowDamage =>
		DeathBlowDamage + (Creature?.PetOwner != null && TransformationTracker.IsActive(FelineTransformation.ID, Creature.PetOwner) ? GuppyFlyBonusDamage : 0);

	private Vector2 _homePosition;
	private bool _hasHomePosition;
	private bool _isDashing;
	private float _hoverPhase;
	private Action? _hoverCallback;

	public override int MinInitialHp => 5;

	public override int MaxInitialHp => 5;

	protected override string VisualsPath => "res://BindingOfTheSpire/pets/fly_procedural";

	public override void SetupSkins(MegaSprite spine, MegaSkeleton skeleton)
	{
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();

		if (Creature.PetOwner == null)
		{
			return;
		}

		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? ownerNode = room?.GetCreatureNode(Creature.PetOwner.Creature);
		if (room == null || ownerNode == null || !GodotObject.IsInstanceValid(ownerNode))
		{
			return;
		}

		double angleRadians = 0.0;
		foreach (Creature ally in Creature.CombatState.Allies.Where(creature => creature.Monster is Fly))
		{
			NCreature? flyNode = room.GetCreatureNode(ally);
			if (flyNode == null || !GodotObject.IsInstanceValid(flyNode))
			{
				continue;
			}

			Vector2 orbitPosition = new Vector2(
				(float)(ownerNode.Position.X + Math.Cos(angleRadians) * OrbitRadius),
				(float)(ownerNode.Position.Y + Math.Sin(angleRadians) * OrbitRadius));
			flyNode.Position = orbitPosition;

			if (ally.Monster is Fly flyMonster)
			{
				flyMonster._homePosition = orbitPosition;
				flyMonster._hasHomePosition = true;
				flyMonster.EnsureIdleHoverAttached(flyNode);
			}

			angleRadians -= OrbitAngleStep;
		}
	}

	private void EnsureIdleHoverAttached(NCreature flyNode)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || _hoverCallback != null)
		{
			return;
		}

		SceneTree? tree = flyNode.GetTree();
		if (tree == null)
		{
			return;
		}

		_hoverPhase = EmbeddedAssetHelper.NextVisualInt(628) / 100f;
		_hoverCallback = () =>
		{
			if (!GodotObject.IsInstanceValid(flyNode) || Creature.IsDead)
			{
				DetachIdleHover(tree);
				return;
			}

			if (_isDashing || !_hasHomePosition)
			{
				return;
			}

			_hoverPhase += 0.065f;
			Vector2 hoverOffset = new Vector2(
				Mathf.Sin(_hoverPhase * 0.85f) * 8f,
				Mathf.Cos(_hoverPhase * 1.7f) * 10f);
			flyNode.Position = _homePosition + hoverOffset;
		};

		tree.ProcessFrame += _hoverCallback;
		flyNode.TreeExiting += () => DetachIdleHover(tree);
	}

	private void DetachIdleHover(SceneTree tree)
	{
		if (_hoverCallback == null)
		{
			return;
		}

		try
		{
			tree.ProcessFrame -= _hoverCallback;
		}
		catch
		{
		}
		_hoverCallback = null;
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState deathBlowState = new MoveState("SWING_2", DeathBlowMove, new DeathBlowIntent(() => EffectiveDeathBlowDamage));
		deathBlowState.FollowUpState = deathBlowState;
		return new MonsterMoveStateMachine([deathBlowState], deathBlowState);
	}

	private Creature? PickDeterministicTarget(IReadOnlyList<Creature> targets)
	{
		List<Creature> aliveTargets = targets.Where(target => target is { IsAlive: true }).ToList();
		if (aliveTargets.Count == 0)
		{
			aliveTargets = CombatState?.HittableEnemies.Where(enemy => enemy.IsAlive).ToList() ?? [];
		}

		if (aliveTargets.Count == 0)
		{
			return null;
		}

		Rng? targetRng = (Creature.PetOwner ?? Creature.Player)?.RunState?.Rng?.CombatTargets;
		return targetRng != null ? targetRng.NextItem(aliveTargets) : aliveTargets[0];
	}

	private async Task DeathBlowMove(IReadOnlyList<Creature> targets)
	{
		if (targets.Count == 0)
		{
			return;
		}

		Creature? victim = PickDeterministicTarget(targets);
		if (victim == null)
		{
			return;
		}

		await ExecuteDashAttackAsync(victim, EffectiveDeathBlowDamage, isDeathBlow: true);
		await CreatureCmd.Kill(Creature);
	}

	private async Task ExecuteDashAttackAsync(Creature victim, int damage, bool isDeathBlow)
	{
		bool damageExecuted = false;
		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? flyNode = room?.GetCreatureNode(Creature);
		NCreature? victimNode = room?.GetCreatureNode(victim);
		bool canAnimate = !TestMode.IsOn
			&& !NonInteractiveMode.IsActive
			&& room != null
			&& flyNode != null
			&& GodotObject.IsInstanceValid(flyNode)
			&& victimNode != null
			&& GodotObject.IsInstanceValid(victimNode);

		Vector2 startPosition = flyNode != null && GodotObject.IsInstanceValid(flyNode)
			? flyNode.Position
			: _homePosition;
		if (!_hasHomePosition && flyNode != null && GodotObject.IsInstanceValid(flyNode))
		{
			_homePosition = startPosition;
			_hasHomePosition = true;
		}

		try
		{
			if (canAnimate && flyNode != null && victimNode != null)
			{
				_isDashing = true;
				Vector2 targetPosition = flyNode.GetParent() is Node2D parent2D
					? parent2D.ToLocal(victimNode.VfxSpawnPosition)
					: victimNode.VfxSpawnPosition;

				Vector2 delta = targetPosition - startPosition;
				Vector2 direction = delta.LengthSquared() > 1f ? delta.Normalized() : Vector2.Right;
				Vector2 windupPosition = startPosition - direction * 36f;

				const int windupSteps = 3;
				for (int step = 1; step <= windupSteps; step++)
				{
					if (GodotObject.IsInstanceValid(flyNode))
					{
						flyNode.Position = startPosition.Lerp(windupPosition, step / (float)windupSteps);
					}
					await Cmd.Wait(0.018f, ignoreCombatEnd: true);
				}

				const int dashSteps = 6;
				for (int step = 1; step <= dashSteps; step++)
				{
					float progress = step / (float)dashSteps;
					if (GodotObject.IsInstanceValid(flyNode))
					{
						flyNode.Position = windupPosition.Lerp(targetPosition, progress * progress);
					}
					await Cmd.Wait(0.020f, ignoreCombatEnd: true);
				}

				try
				{
					room?.PlaySplashVfx(victim, new Color(0.40f, 0.78f, 1.0f, 1.0f));
				}
				catch
				{
				}

				damageExecuted = true;
				await ExecuteSingleTargetAttackAsync(victim, damage);

				if (isDeathBlow)
				{
					Vector2 poofPosition = GodotObject.IsInstanceValid(victimNode)
						? victimNode.VfxSpawnPosition
						: targetPosition;
					RelicPresentationHelper.PlayPoofSmallAtPosition(
						poofPosition,
						new Color(0.55f, 0.85f, 1.0f, 0.95f),
						scale: 1.65f);
					RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.SummonPoofWavs, volume: 0.55f);

					if (GodotObject.IsInstanceValid(flyNode) && flyNode.Visuals != null && GodotObject.IsInstanceValid(flyNode.Visuals))
					{
						flyNode.Visuals.Visible = false;
					}
				}
				else
				{
					const int returnSteps = 6;
					for (int step = 1; step <= returnSteps; step++)
					{
						float progress = step / (float)returnSteps;
						float easedOut = 1f - (1f - progress) * (1f - progress);
						if (GodotObject.IsInstanceValid(flyNode))
						{
							flyNode.Position = targetPosition.Lerp(_homePosition, easedOut);
						}
						await Cmd.Wait(0.022f, ignoreCombatEnd: true);
					}
				}
			}
			else
			{
				damageExecuted = true;
				await ExecuteSingleTargetAttackAsync(victim, damage);
			}
		}
		finally
		{
			_isDashing = false;
			if (!damageExecuted && victim.IsAlive)
			{
				await ExecuteSingleTargetAttackAsync(victim, damage);
			}

			if (!isDeathBlow && flyNode != null && GodotObject.IsInstanceValid(flyNode) && _hasHomePosition)
			{
				flyNode.Position = _homePosition;
			}
		}
	}

	private async Task ExecuteSingleTargetAttackAsync(Creature victim, int damage)
	{
		AttackCommand command = CreatePetAttack(damage);
		command.WithNoAttackerAnim();
		command.Targeting(victim);
		await command.Execute(null);

		if (victim.IsAlive && HasAliveRottenBaby())
		{
			await PowerCmd.Apply<PoisonPower>(
				new ThrowingPlayerChoiceContext(),
				victim,
				RottenBabyBonusPoison,
				Creature,
				null);
		}
	}

	private bool HasAliveRottenBaby()
	{
		return Creature.CombatState?.Allies.Any(ally =>
			ally.IsAlive
			&& ally.PetOwner == Creature.PetOwner
			&& ally.Monster is RottenBaby) == true;
	}
}
