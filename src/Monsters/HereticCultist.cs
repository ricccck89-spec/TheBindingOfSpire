using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Monsters;

/// <summary>
/// Summoned minion for The Heretic (狂信徒).
/// Alternates between buffing The Heretic's ritual (Strength + Block) and firing a purple bolt with a forward lunge.
/// </summary>
public class HereticCultist : MonsterModel
{
	private const int BaseHp = 48;
	private const int HighAscHp = 55;
	private const int BoltBaseDmg = 6;
	private const int BoltHighDmg = 7;
	private const int ChantBlock = 6;

	private Vector2 _homePosition;
	private bool _hasHomePosition;

	private int BoltDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, BoltHighDmg, BoltBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/heretic_cultist_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	public void SetHomePosition(Vector2 pos)
	{
		_homePosition = pos;
		_hasHomePosition = true;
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

	private async Task TweenPositionAsync(NCreature node, Vector2 destination, float duration)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || !GodotObject.IsInstanceValid(node) || NCombatRoom.Instance == null)
		{
			if (GodotObject.IsInstanceValid(node))
			{
				node.Position = destination;
			}
			return;
		}

		Tween tween = NCombatRoom.Instance.CreateTween().SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.InOut);
		tween.TweenProperty(node, "position", destination, duration);
		await tween.AwaitFinished(NCombatRoom.Instance);
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState chant = new("CULTIST_CHANT_MOVE", ExecuteChantAsync, new BuffIntent(), new DefendIntent());
		MoveState bolt = new("CULTIST_BOLT_MOVE", ExecuteBoltAsync, new SingleAttackIntent(BoltDmg));

		chant.FollowUpState = bolt;
		bolt.FollowUpState = chant;

		return new MonsterMoveStateMachine([chant, bolt], chant);
	}

	public override async Task AfterAddedToRoom()
	{
		await PowerCmd.Apply<MinionPower>(Choice, Creature, 1m, Creature, null);
		// Non-blocking respawn animation so all cultists spawn immediately at their assigned flank positions.
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.PlayAnim("Respawn");
			TaskHelper.RunSafely(ReturnToIdleAfterRespawnAsync(actor));
		}
	}

	private static async Task ReturnToIdleAfterRespawnAsync(IsaacBossAnm2Actor actor)
	{
		await actor.WaitUntilSpecificEventTriggered("End", 1.1f);
		if (GodotObject.IsInstanceValid(actor))
		{
			actor.PlayAnim("Idle");
		}
	}

	private async Task ExecuteChantAsync(IReadOnlyList<Creature> _)
	{
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.9f);
		}

		Creature? boss = CombatState.Enemies.FirstOrDefault(e => e.IsAlive && e.Monster is Heretic);
		Creature buffTarget = boss ?? Creature;

		NCreature? cNode = ResolveNode();
		NCreature? bNode = NCombatRoom.Instance?.GetCreatureNode(buffTarget);
		if (cNode != null && GodotObject.IsInstanceValid(cNode))
		{
			Vector2 bossCenter = bNode != null && GodotObject.IsInstanceValid(bNode)
				? bNode.VfxSpawnPosition
				: cNode.VfxSpawnPosition;
			HereticVfxHelper.PlayCultistChantVfx(cNode.GlobalPosition, bossCenter);
		}

		await PowerCmd.Apply<StrengthPower>(Choice, buffTarget, 1m, Creature, null);
		await CreatureCmd.GainBlock(buffTarget, ChantBlock, ValueProp.Move, null);
		if (boss != null)
		{
			await PowerCmd.Apply<HereticRitualPower>(Choice, boss, 1m, Creature, null);
		}

		if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("End", 1.0f);
			actor.PlayAnim("Idle");
		}
	}

	private async Task ExecuteBoltAsync(IReadOnlyList<Creature> targets)
	{
		NCreature? node = ResolveNode();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.Position;
			_hasHomePosition = true;
		}

		if (node != null && _hasHomePosition)
		{
			await TweenPositionAsync(node, _homePosition + new Vector2(-130f, 0f), 0.20f);
		}

		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.9f);
		}

		Creature? victim = targets.FirstOrDefault(t => t.IsAlive)
			?? CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		NCreature? vNode = victim != null ? NCombatRoom.Instance?.GetCreatureNode(victim) : null;
		if (node != null && GodotObject.IsInstanceValid(node) && vNode != null && GodotObject.IsInstanceValid(vNode))
		{
			await HereticVfxHelper.PlayCultistBoltVfxAsync(node.VfxSpawnPosition, vNode.VfxSpawnPosition);
		}

		await DamageCmd.Attack(BoltDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && _hasHomePosition)
		{
			await TweenPositionAsync(node, _homePosition, 0.24f);
		}
		actor?.PlayAnim("Idle");
	}
}
