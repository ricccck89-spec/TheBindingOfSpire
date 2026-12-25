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
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

public class GeminiContusion : MonsterModel
{
	private const int BaseHp = 82;
	private const int HighAscHp = 90;

	private const int ChaseBaseDmg = 10;
	private const int ChaseHighDmg = 12;

	private const int ChargeBaseDmg = 16;
	private const int ChargeHighDmg = 19;

	private Vector2 _homePosition;
	private bool _hasHomePosition;

	private int ChaseDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ChaseHighDmg, ChaseBaseDmg);
	private int ChargeDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ChargeHighDmg, ChargeBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 0.8f;
	public override bool ShouldFadeAfterDeath => true;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/gemini_contusion_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState chase = new("CHASE_MOVE", ExecuteChaseAsync, new SingleAttackIntent(ChaseDmg));
		MoveState charge = new("CHARGE_MOVE", ExecuteChargeAsync, new SingleAttackIntent(ChargeDmg));
		MoveState pant = new("PANT_MOVE", ExecutePantAsync, new StunIntent());

		chase.FollowUpState = charge;
		charge.FollowUpState = pant;
		pant.FollowUpState = chase;

		return new MonsterMoveStateMachine([chase, charge, pant], chase);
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

	private GeminiContusionVisualNode? ResolveVisualNode()
	{
		try
		{
			return ResolveNode()?.Visuals?.GetNodeOrNull<GeminiContusionVisualNode>("%Visuals");
		}
		catch
		{
			return null;
		}
	}

	private void HandleDeath(Creature _)
	{
		GeminiContusionVisualNode? visual = ResolveVisualNode();
		visual?.BodyActor.PlayAnim("Death");
		visual?.HeadActor.PlayAnim("Death");
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_splatter.wav", 0.72f);

		try
		{
			foreach (Creature enemy in CombatState.Enemies.ToList())
			{
				if (enemy.IsAlive && enemy.Monster is GeminiSuture suture)
				{
					suture.NotifyTwinDied();
				}
			}
		}
		catch
		{
		}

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

	private async Task ExecuteChaseAsync(IReadOnlyList<Creature> _)
	{
		NCreature? node = ResolveNode();
		GeminiContusionVisualNode? visual = ResolveVisualNode();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		visual?.BodyActor.PlayAnim("WalkHori");
		visual?.HeadActor.PlayAnim("IdleHead");
		EmbeddedAssetHelper.PlayEmbeddedWav("gemini_step.wav", 0.62f);

		if (node != null)
		{
			await TweenPositionAsync(node, _homePosition + new Vector2(-130f, 0f), 0.28f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
		}

		await DamageCmd.Attack(ChaseDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && _hasHomePosition)
		{
			await TweenPositionAsync(node, _homePosition, 0.25f, Tween.TransitionType.Sine, Tween.EaseType.Out);
		}

		visual?.BodyActor.PlayAnim("Idle");
	}

	private async Task ExecuteChargeAsync(IReadOnlyList<Creature> _)
	{
		NCreature? node = ResolveNode();
		GeminiContusionVisualNode? visual = ResolveVisualNode();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.GlobalPosition;
			_hasHomePosition = true;
		}

		visual?.BodyActor.PlayAnim("RageBody");
		visual?.HeadActor.PlayAnim("IdleHead");
		EmbeddedAssetHelper.PlayEmbeddedWav("gemini_step.wav", 0.8f, 1.15f);

		if (node != null)
		{
			await TweenPositionAsync(node, _homePosition + new Vector2(-210f, 0f), 0.22f, Tween.TransitionType.Cubic, Tween.EaseType.In);
		}

		await DamageCmd.Attack(ChargeDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (node != null && _hasHomePosition)
		{
			await TweenPositionAsync(node, _homePosition, 0.32f, Tween.TransitionType.Sine, Tween.EaseType.Out);
		}

		visual?.BodyActor.PlayAnim("Idle");
		visual?.HeadActor.PlayAnim("Pant");
	}

	private async Task ExecutePantAsync(IReadOnlyList<Creature> _)
	{
		GeminiContusionVisualNode? visual = ResolveVisualNode();
		visual?.BodyActor.PlayAnim("Idle");
		visual?.HeadActor.PlayAnim("Pant");
		await Cmd.Wait(0.45f);
		await PowerCmd.Apply<VulnerablePower>(Choice, Creature, 1m, Creature, null);
	}
}
