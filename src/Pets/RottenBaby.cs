using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class RottenBaby : AbstractPet
{
	public BindingOfTheSpire.Relics.RottenBaby? relic;

	public override int MinInitialHp => 5;

	public override int MaxInitialHp => 5;

	protected override string VisualsPath => "res://BindingOfTheSpire/pets/rotten_baby_procedural";

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState passiveState = new MoveState("PASSIVE", IdleMove, new BuffIntent());
		passiveState.FollowUpState = passiveState;
		return new MonsterMoveStateMachine([passiveState], passiveState);
	}

	private static Task IdleMove(IReadOnlyList<Creature> targets) => Task.CompletedTask;

	public async Task SpawnFlyAsync()
	{
		if (!Creature.IsAlive || Creature.PetOwner == null)
		{
			return;
		}

		try
		{
			if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
			{
				NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
				if (node != null && GodotObject.IsInstanceValid(node))
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(node.VfxSpawnPosition, new Color(0.65f, 0.90f, 1.0f, 0.90f), 1.35f);
					if (node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
					{
						Vector2 baseScale = node.Visuals.Scale;
						Tween bounce = node.Visuals.CreateTween();
						bounce.TweenProperty(node.Visuals, "scale", new Vector2(baseScale.X * 1.24f, baseScale.Y * 0.80f), 0.10).SetEase(Tween.EaseType.Out);
						bounce.TweenProperty(node.Visuals, "scale", baseScale, 0.18).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
					}
				}
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.55f, 1.08f, 60);
			}
		}
		catch
		{
		}

		Creature summonedFly = await PlayerCmd.AddPet<Fly>(Creature.PetOwner);
		await summonedFly.Monster.AfterAddedToRoom();
	}
}
