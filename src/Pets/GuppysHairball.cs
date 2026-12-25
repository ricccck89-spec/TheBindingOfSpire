using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class GuppysHairball : AbstractPet
{
	private const int BaseHitDamage = 5;
	private const int FatalStackGain = 2;
	private const float BaseSpriteScale = 1.1f;

	public BindingOfTheSpire.Relics.GuppysHairball? relic;

	public override int MinInitialHp => 5;

	public override int MaxInitialHp => 5;

	protected override string VisualsPath => "res://BindingOfTheSpire/pets/guppys_hairball_procedural";

	private BindingOfTheSpire.Relics.GuppysHairball? ResolveRelic() =>
		relic ?? Creature?.PetOwner?.Relics.OfType<BindingOfTheSpire.Relics.GuppysHairball>().FirstOrDefault();

	private int CurrentDamage => ResolveRelic()?.HitDamage ?? BaseHitDamage;

	private int CurrentTier => ResolveRelic()?.Tier ?? 1;

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();

		if (Creature.PetOwner != null && NCombatRoom.Instance != null)
		{
			NCreature? ownerNode = NCombatRoom.Instance.GetCreatureNode(Creature.PetOwner.Creature);
			NCreature? petNode = NCombatRoom.Instance.GetCreatureNode(Creature);
			if (ownerNode != null && petNode != null && GodotObject.IsInstanceValid(ownerNode) && GodotObject.IsInstanceValid(petNode))
			{
				petNode.Position = new Vector2(
					ownerNode.Position.X + 384f,
					ownerNode.Position.Y - 384f);
			}
		}

		ApplyTierVisualScale();
	}

	public async Task RefreshTierVisualAndIntentAsync()
	{
		ApplyTierVisualScale();
		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
		if (node != null && GodotObject.IsInstanceValid(node))
		{
			await node.UpdateIntent(GetTargets());
			await RevealCreatureIntentsAsync(node);
		}
	}

	private void ApplyTierVisualScale()
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
			if (node == null || !GodotObject.IsInstanceValid(node) || node.Visuals == null || !GodotObject.IsInstanceValid(node.Visuals))
			{
				return;
			}

			Sprite2D? sprite = node.Visuals.GetNodeOrNull<Sprite2D>("%Visuals")
				?? node.Visuals.GetNodeOrNull<Sprite2D>("Visuals");
			if (sprite == null || !GodotObject.IsInstanceValid(sprite))
			{
				return;
			}

			float tierMult = CurrentTier switch
			{
				3 => 1.55f,
				2 => 1.25f,
				_ => 1.0f
			};
			sprite.Scale = Vector2.One * (BaseSpriteScale * tierMult);
		}
		catch
		{
		}
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState hitState = new MoveState("HIT", HitMove, new SingleAttackIntent(() => (decimal)CurrentDamage));
		hitState.FollowUpState = hitState;
		return new MonsterMoveStateMachine([hitState], hitState);
	}

	private async Task HitMove(IReadOnlyList<Creature> targets)
	{
		List<Creature> alive = CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.OrderBy(enemy => enemy.CurrentHp)
			.ThenBy(enemy => enemy.CombatId ?? int.MaxValue)
			.ToList();
		if (alive.Count == 0)
		{
			return;
		}

		int damage = CurrentDamage;
		int tier = CurrentTier;
		Creature primaryTarget = alive[0];

		PlayLungeAnimation();

		AttackCommand primaryCmd = CreatePetAttack(damage);
		primaryCmd.Targeting(primaryTarget);
		primaryCmd.WithHitFx("vfx/vfx_bite");
		await primaryCmd.Execute(null);

		await ProcessFatalKillsAsync(primaryCmd);

		if (tier >= 2)
		{
			Creature? splashTarget = CombatState.HittableEnemies
				.Where(enemy => enemy.IsAlive && enemy != primaryTarget)
				.OrderBy(enemy => enemy.CurrentHp)
				.ThenBy(enemy => enemy.CombatId ?? int.MaxValue)
				.FirstOrDefault();
			if (splashTarget != null)
			{
				int splashDamage = Math.Max(1, damage / 2);
				AttackCommand splashCmd = CreatePetAttack(splashDamage);
				splashCmd.Targeting(splashTarget);
				splashCmd.WithHitFx("vfx/vfx_bite");
				await splashCmd.Execute(null);
				await ProcessFatalKillsAsync(splashCmd);
			}
		}
	}

	private void PlayLungeAnimation()
	{
		try
		{
			if (TestMode.IsOn || NonInteractiveMode.IsActive)
			{
				return;
			}

			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
			if (node != null && GodotObject.IsInstanceValid(node) && node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
			{
				Vector2 baseScale = node.Visuals.Scale;
				Tween lunge = node.Visuals.CreateTween();
				lunge.TweenProperty(node.Visuals, "scale", baseScale * 1.28f, 0.10).SetEase(Tween.EaseType.Out);
				lunge.TweenProperty(node.Visuals, "scale", baseScale, 0.18).SetEase(Tween.EaseType.InOut);
			}
		}
		catch
		{
		}
	}

	private async Task ProcessFatalKillsAsync(AttackCommand command)
	{
		BindingOfTheSpire.Relics.GuppysHairball? ownerRelic = ResolveRelic();
		if (ownerRelic == null || command.Results == null)
		{
			return;
		}

		foreach (DamageResult result in command.Results.SelectMany(batch => batch))
		{
			bool shouldTriggerFatal = result.Receiver.Powers.All(power => power.ShouldOwnerDeathTriggerFatal());
			if (result.WasTargetKilled && shouldTriggerFatal)
			{
				try
				{
					if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
					{
						NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
						if (node != null && GodotObject.IsInstanceValid(node))
						{
							RelicPresentationHelper.PlayPoofSmallAtPosition(node.VfxSpawnPosition, new Color(1.0f, 0.35f, 0.35f, 0.92f), 1.45f);
						}
						RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.45f, 1.2f, 60);
					}
				}
				catch
				{
				}

				await ownerRelic.AddStacksAsync(FatalStackGain);
			}
		}
	}
}
