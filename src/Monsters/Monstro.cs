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
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

public class Monstro : MonsterModel
{
	private const int BaseHp = 115;
	private const int HighAscHp = 125;

	private const int HopBaseDmg = 12;
	private const int HopHighDmg = 14;

	private const int SpitBaseDmg = 3;
	private const int SpitHighDmg = 4;
	private const int SpitHits = 4;
	private const int SpitFrail = 1;

	private const int JumpBlock = 10;

	private const int SlamBaseDmg = 18;
	private const int SlamHighDmg = 21;
	private const int SlamWeak = 1;

	private Vector2 _homePosition;
	private bool _hasHomePosition;
	private Vector2 _visualHomePos = new(0f, -32f);

	private int HopDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, HopHighDmg, HopBaseDmg);
	private int SpitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SpitHighDmg, SpitBaseDmg);
	private int SlamDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SlamHighDmg, SlamBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 1.8f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/monstro_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState hop = new("HOP_MOVE", ExecuteHopAsync, new SingleAttackIntent(HopDmg));
		MoveState spit = new("BLOOD_SPIT_MOVE", ExecuteBloodSpitAsync, new MultiAttackIntent(SpitDmg, SpitHits), new DebuffIntent());
		MoveState jumpUp = new("BIG_JUMP_UP_MOVE", ExecuteJumpUpAsync, new BuffIntent(), new DefendIntent());
		MoveState jumpLand = new("BIG_JUMP_LAND_MOVE", ExecuteJumpLandAsync, new SingleAttackIntent(SlamDmg), new DebuffIntent());

		hop.FollowUpState = spit;
		spit.FollowUpState = jumpUp;
		jumpUp.FollowUpState = jumpLand;
		jumpLand.FollowUpState = hop;

		return new MonsterMoveStateMachine([hop, spit, jumpUp, jumpLand], hop);
	}

	public override Task AfterAddedToRoom()
	{
		NCreature? node = ResolveNode();
		if (node != null)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}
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

	private Node2D? ResolveVisualRoot()
	{
		try
		{
			return ResolveNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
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
			return ResolveVisualRoot()?.GetNodeOrNull<IsaacBossAnm2Actor>("Main");
		}
		catch
		{
			return null;
		}
	}

	private void HandleDeath(Creature _)
	{
		Node2D? visualRoot = ResolveVisualRoot();
		if (visualRoot != null)
		{
			visualRoot.Position = _visualHomePos;
			visualRoot.Modulate = Colors.White;
		}
		IsaacBossAnm2Actor? actor = ResolveActor();
		actor?.PlayAnim("Death");
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_splatter.wav", 0.78f);
		Creature.Died -= HandleDeath;
	}

	private static async Task TweenPositionAsync(NCreature? node, Vector2 targetPos, float duration, Tween.TransitionType trans, Tween.EaseType ease)
	{
		if (node == null || !GodotObject.IsInstanceValid(node))
		{
			return;
		}
		Tween tween = node.CreateTween();
		tween.SetTrans(trans);
		tween.SetEase(ease);
		tween.TweenProperty(node, "global_position", targetPos, duration);
		await Cmd.Wait(duration);
	}

	private NCreature? ResolvePrimaryTargetNode(IReadOnlyList<Creature> targets)
	{
		try
		{
			Creature? target = targets.FirstOrDefault(t => t != null && t.IsAlive)
				?? CombatState.Players.FirstOrDefault(p => p.Creature.IsAlive)?.Creature;
			if (target == null)
			{
				return null;
			}
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(target);
			return node != null && GodotObject.IsInstanceValid(node) ? node : null;
		}
		catch
		{
			return null;
		}
	}

	private async Task ExecuteHopAsync(IReadOnlyList<Creature> targets)
	{
		NCreature? node = ResolveNode();
		NCreature? targetNode = ResolvePrimaryTargetNode(targets);
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Walk");
		}
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_roar.wav", 0.65f, 1.08f);

		if (node != null)
		{
			Vector2 dest = targetNode != null
				? _homePosition.Lerp(targetNode.GlobalPosition, 0.72f)
				: _homePosition + new Vector2(-220f, 0f);
			Vector2 peak = _homePosition.Lerp(dest, 0.55f) + new Vector2(0f, -65f);
			await TweenPositionAsync(node, peak, 0.22f, Tween.TransitionType.Quad, Tween.EaseType.Out);
			await TweenPositionAsync(node, dest, 0.16f, Tween.TransitionType.Quad, Tween.EaseType.In);
		}
		else if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("Land", 0.9f);
		}

		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_stomp.wav", 0.72f);
		await DamageCmd.Attack(HopDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && _hasHomePosition)
		{
			await TweenPositionAsync(node, _homePosition, 0.30f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
		}
	}

	private async Task ExecuteBloodSpitAsync(IReadOnlyList<Creature> targets)
	{
		IsaacBossAnm2Actor? actor = ResolveActor();
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_roar.wav", 0.75f);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Taunt");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 1.1f);
		}

		EmbeddedAssetHelper.PlayEmbeddedWav("sfx_blood_fire.wav", 0.76f);
		await DamageCmd.Attack(SpitDmg).WithHitCount(SpitHits).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<FrailPower>(Choice, targets, SpitFrail, Creature, null);
	}

	private async Task ExecuteJumpUpAsync(IReadOnlyList<Creature> _)
	{
		IsaacBossAnm2Actor? actor = ResolveActor();
		Node2D? visualRoot = ResolveVisualRoot();
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_roar.wav", 0.7f, 0.92f);

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("JumpUp");
			await actor.WaitUntilSpecificEventTriggered("Jump", 0.7f);
		}

		if (visualRoot != null && GodotObject.IsInstanceValid(visualRoot))
		{
			Tween tween = visualRoot.CreateTween();
			tween.SetParallel(true);
			tween.TweenProperty(visualRoot, "position", _visualHomePos + new Vector2(0f, -150f), 0.35f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			tween.TweenProperty(visualRoot, "modulate", new Color(1f, 1f, 1f, 0.38f), 0.35f);
			await Cmd.Wait(0.35f);
		}

		await CreatureCmd.GainBlock(Creature, JumpBlock, ValueProp.Move, null);
		await PowerCmd.Apply<MonstroAirbornePower>(Choice, Creature, 1m, Creature, null);
	}

	private async Task ExecuteJumpLandAsync(IReadOnlyList<Creature> targets)
	{
		NCreature? node = ResolveNode();
		NCreature? targetNode = ResolvePrimaryTargetNode(targets);
		IsaacBossAnm2Actor? actor = ResolveActor();
		Node2D? visualRoot = ResolveVisualRoot();

		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		// Reposition Monstro directly above the target player before slamming down onto them.
		if (node != null && targetNode != null)
		{
			node.GlobalPosition = targetNode.GlobalPosition + new Vector2(18f, 0f);
		}

		if (visualRoot != null && GodotObject.IsInstanceValid(visualRoot))
		{
			visualRoot.Position = _visualHomePos + new Vector2(0f, -260f);
			Tween tween = visualRoot.CreateTween();
			tween.SetParallel(true);
			tween.TweenProperty(visualRoot, "position", _visualHomePos, 0.24f)
				.SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
			tween.TweenProperty(visualRoot, "modulate", Colors.White, 0.18f);
			await Cmd.Wait(0.24f);
		}

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("JumpDown");
			await actor.WaitUntilSpecificEventTriggered("Land", 1.2f);
		}

		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_stomp.wav", 0.9f, 0.9f);
		EmbeddedAssetHelper.PlayEmbeddedWav("sfx_blood_fire.wav", 0.72f);

		await DamageCmd.Attack(SlamDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<WeakPower>(Choice, targets, SlamWeak, Creature, null);

		MonstroAirbornePower? airborne = Creature.GetPower<MonstroAirbornePower>();
		if (airborne != null)
		{
			await PowerCmd.Remove(airborne);
		}

		// Hop back from the player to Monstro's home slot.
		if (node != null && _hasHomePosition)
		{
			await Cmd.Wait(0.18f);
			Vector2 returnPeak = node.GlobalPosition.Lerp(_homePosition, 0.5f) + new Vector2(0f, -75f);
			await TweenPositionAsync(node, returnPeak, 0.22f, Tween.TransitionType.Quad, Tween.EaseType.Out);
			await TweenPositionAsync(node, _homePosition, 0.20f, Tween.TransitionType.Quad, Tween.EaseType.In);
		}
	}
}
