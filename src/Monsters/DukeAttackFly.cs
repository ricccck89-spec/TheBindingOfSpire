using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

public class DukeAttackFly : MonsterModel
{
	private const int BaseHp = 10;
	private const int HighAscHp = 12;
	private const int BiteBaseDmg = 4;
	private const int BiteHighDmg = 5;

	private int BiteDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, BiteHighDmg, BiteBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 0.45f;
	public override bool ShouldFadeAfterDeath => true;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/duke_attack_fly_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState bite = new("FLY_BITE_MOVE", ExecuteBiteAsync, new SingleAttackIntent(BiteDmg));
		bite.FollowUpState = bite;
		return new MonsterMoveStateMachine([bite], bite);
	}

	public override Task AfterAddedToRoom()
	{
		Creature.Died += HandleDeath;
		return Task.CompletedTask;
	}

	private NCreature? ResolveNode()
	{
		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
			return node != null && GodotObject.IsInstanceValid(node) ? node : null;
		}
		catch
		{
			return null;
		}
	}

	private IsaacBossAnm2Actor? ResolveActor()
	{
		try
		{
			return ResolveNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals")?.GetNodeOrNull<IsaacBossAnm2Actor>("Main");
		}
		catch
		{
			return null;
		}
	}

	private void HandleDeath(Creature _)
	{
		ResolveActor()?.PlayAnim("Die");
		Creature.Died -= HandleDeath;
	}

	private async Task ExecuteBiteAsync(IReadOnlyList<Creature> _)
	{
		NCreature? node = ResolveNode();
		Vector2 origin = node?.GlobalPosition ?? Vector2.Zero;
		if (node != null && GodotObject.IsInstanceValid(node))
		{
			Tween dash = node.CreateTween();
			dash.TweenProperty(node, "global_position", origin + new Vector2(-110f, 10f), 0.16f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			await Cmd.Wait(0.16f);
		}

		EmbeddedAssetHelper.PlayEmbeddedWav("duke_swarm.wav", 0.42f, 1.25f);
		await DamageCmd.Attack(BiteDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && GodotObject.IsInstanceValid(node))
		{
			Tween back = node.CreateTween();
			back.TweenProperty(node, "global_position", origin, 0.2f)
				.SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			await Cmd.Wait(0.2f);
		}
	}
}
