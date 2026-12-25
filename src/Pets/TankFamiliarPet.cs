using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class TankFamiliarPet : AbstractPet
{
	public string DisplayName { get; set; } = "HALO_OF_FLIES.title";
	public string EmbeddedTextureFile { get; set; } = "";
	public int HpAmount { get; set; } = 20;
	public int TurnAttackDamage { get; set; }
	public bool TurnAttackUnblockable { get; set; }
	public int ThornsAmount { get; set; }
	public int DeathAoeDamage { get; set; }

	public override LocString Title => new LocString("relics", DisplayName);
	public override int MinInitialHp => Math.Max(1, HpAmount);
	public override int MaxInitialHp => Math.Max(1, HpAmount);
	protected override string VisualsPath => "res://BindingOfTheSpire/pets/punching_bag_procedural";

	public void MergeStats(int extraHp, int extraThorns, int extraAttack, bool unblockable, int extraDeathAoe)
	{
		HpAmount += Math.Max(0, extraHp);
		ThornsAmount += Math.Max(0, extraThorns);
		TurnAttackDamage += Math.Max(0, extraAttack);
		TurnAttackUnblockable |= unblockable;
		DeathAoeDamage += Math.Max(0, extraDeathAoe);
		if (Creature != null)
		{
			Creature.SetMaxHpInternal(Math.Max(1, HpAmount));
			Creature.SetCurrentHpInternal(Math.Max(1, HpAmount));
		}
	}

	public override async Task AfterAddedToRoom()
	{
		await base.AfterAddedToRoom();

		if (Creature.PetOwner != null)
		{
			try
			{
				NCreature ownerNode = NCombatRoom.Instance.GetCreatureNode(Creature.PetOwner.Creature);
				NCreature petNode = NCombatRoom.Instance.GetCreatureNode(Creature);
				// Clean single guard slot above-right of player, never overlapping player's own HP bar
				petNode.Position = new Vector2(ownerNode.Position.X + 215f, ownerNode.Position.Y - 195f);

				if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
				{
					if (!string.IsNullOrEmpty(EmbeddedTextureFile))
					{
						Texture2D? tex = EmbeddedAssetHelper.LoadTexture(EmbeddedTextureFile);
						if (tex != null && petNode.Visuals != null && GodotObject.IsInstanceValid(petNode.Visuals))
						{
							Sprite2D? spr = petNode.Visuals.GetNodeOrNull<Sprite2D>("%Visuals");
							if (spr != null && GodotObject.IsInstanceValid(spr))
							{
								FamiliarSpriteCatalog.ApplyToSprite(spr, tex, EmbeddedTextureFile, sizeMultiplier: 1.08f);
								Vector2 basePos = spr.Position;
								Tween bob = spr.CreateTween();
								bob.SetLoops();
								bob.TweenProperty(spr, "position:y", basePos.Y - 6f, 0.75).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
								bob.TweenProperty(spr, "position:y", basePos.Y + 6f, 0.75).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
							}
						}
					}
					RelicPresentationHelper.PlayPoofSmallAtPosition(petNode.VfxSpawnPosition, new Color(0.95f, 0.92f, 0.85f, 0.90f), 1.35f);
					RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.SummonPoofWavs, 0.45f);
				}
			}
			catch
			{
			}
		}

		Creature.SetMaxHpInternal(Math.Max(1, HpAmount));
		Creature.SetCurrentHpInternal(Math.Max(1, HpAmount));
		var ctx = new ThrowingPlayerChoiceContext();
		await PowerCmd.Apply<ScapegoatPower>(ctx, Creature, 1m, Creature, null);
		if (ThornsAmount > 0)
		{
			await PowerCmd.Apply<ThornsPower>(ctx, Creature, ThornsAmount, Creature, null);
		}
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		AbstractIntent intent = TurnAttackDamage > 0
			? new SingleAttackIntent(TurnAttackDamage)
			: new UnknownIntent();
		MoveState state = new MoveState("FAMILIAR_ACT", ActMove, intent);
		state.FollowUpState = state;
		return new MonsterMoveStateMachine([state], state);
	}

	private async Task ActMove(IReadOnlyList<Creature> targets)
	{
		if (TurnAttackDamage <= 0 || !Creature.IsAlive)
		{
			return;
		}
		var alive = targets.Where(x => x.IsAlive).ToList();
		if (alive.Count == 0)
		{
			return;
		}
		Creature target = alive[0];
		if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
		{
			try
			{
				NCreature? petNode = NCombatRoom.Instance?.GetCreatureNode(Creature);
				NCreature? targetNode = NCombatRoom.Instance?.GetCreatureNode(target);
				if (petNode != null && GodotObject.IsInstanceValid(petNode))
				{
					Sprite2D? spr = petNode.Visuals?.GetNodeOrNull<Sprite2D>("%Visuals");
					if (spr != null && GodotObject.IsInstanceValid(spr))
					{
						FamiliarSpriteCatalog.TriggerAttackFrame(spr, 0.30f);
					}
					if (targetNode != null && GodotObject.IsInstanceValid(targetNode))
					{
						Vector2 originPos = petNode.Position;
						Vector2 dashPos = originPos.Lerp(targetNode.Position, 0.48f);
						Tween lunge = petNode.CreateTween();
						lunge.TweenProperty(petNode, "position", dashPos, 0.12).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
						lunge.TweenProperty(petNode, "position", originPos, 0.18).SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
					}
				}
				IsaacAttackVfx.PlayBloodSplash(target);
				RelicPresentationHelper.PlayEmbeddedSfxVariant(new[] { AudioClipIds.SFX_SPLATTER_1, AudioClipIds.SFX_SPLATTER_2 }, 0.48f, 1.08f);
			}
			catch
			{
			}
		}
		if (TurnAttackUnblockable)
		{
			await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), target, TurnAttackDamage, ValueProp.Unblockable | ValueProp.Unpowered, Creature);
		}
		else
		{
			AttackCommand cmd = CreatePetAttack(TurnAttackDamage);
			cmd.Targeting(target);
			await cmd.Execute(new ThrowingPlayerChoiceContext());
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		await base.AfterDeath(choiceContext, creature, cardSource, wasRemovalPrevented, deathAnimLength);
		if (DeathAoeDamage > 0 && creature == Creature && CombatManager.Instance.IsInProgress)
		{
			var enemies = CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList() ?? [];
			if (enemies.Count > 0)
			{
				RelicPresentationHelper.PlayExplosionVfx(enemies[0], 1.75f);
			}
			foreach (var e in enemies)
			{
				if (e.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, e, DeathAoeDamage, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
