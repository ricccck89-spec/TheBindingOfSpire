using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Pets;

public class PunchingBag : AbstractPet
{
	public BindingOfTheSpire.Relics.PunchingBag? relic;

	public override int MinInitialHp => BindingOfTheSpire.Relics.PunchingBag.BagMaxHp;

	public override int MaxInitialHp => BindingOfTheSpire.Relics.PunchingBag.BagMaxHp;

	protected override string VisualsPath => "res://BindingOfTheSpire/pets/punching_bag_procedural";

	private BindingOfTheSpire.Relics.PunchingBag? ResolveRelic() =>
		relic ?? Creature?.PetOwner?.Relics.OfType<BindingOfTheSpire.Relics.PunchingBag>().FirstOrDefault();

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
					ownerNode.Position.Y - 256f);
				if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(petNode.VfxSpawnPosition, new Color(0.95f, 0.90f, 0.85f, 0.92f), 1.6f);
					RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.SummonPoofWavs, 0.48f);
				}
			}
		}

		await PowerCmd.Apply<ScapegoatPower>(new ThrowingPlayerChoiceContext(), Creature, 1m, Creature, null);
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState idleState = new MoveState("HIT", IdleMove, new DefendIntent());
		idleState.FollowUpState = idleState;
		return new MonsterMoveStateMachine([idleState], idleState);
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		await base.AfterDeath(choiceContext, creature, cardSource, wasRemovalPrevented, deathAnimLength);
		if (creature == Creature && !wasRemovalPrevented)
		{
			ResolveRelic()?.OnBagBroken();
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResolveRelic()?.ResetForNextCombat();
		return Task.CompletedTask;
	}

	private static Task IdleMove(IReadOnlyList<Creature> targets) => Task.CompletedTask;
}
