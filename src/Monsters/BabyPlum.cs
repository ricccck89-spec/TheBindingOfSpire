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
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Monsters;

public class BabyPlum : MonsterModel
{
	private const int BaseHp = 234;
	private const int HighAscHp = 250;
	private const int SpinDmg = 3;
	private const int SpinHits = 5;
	private const int SlamDmg = 18;
	private const int SlamFrail = 1;
	private const int RicochetDmg = 3;
	private const int RicochetBaseHits = 4;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 1.9f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/baby_plum_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private int ComputeRicochetCount()
	{
		try
		{
			int bonus = CombatState.Players.Sum(p => p.Creature.GetPower<FranticPower>()?.Amount ?? 0);
			return RicochetBaseHits + bonus;
		}
		catch (InvalidOperationException)
		{
			return RicochetBaseHits;
		}
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState spin = new("TURN_AROUND_MOVE", ExecuteSpinSprayAsync, new MultiAttackIntent(SpinDmg, SpinHits));
		MoveState slam = new("BASH_MOVE", ExecutePlumSlamAsync, new SingleAttackIntent(SlamDmg), new DebuffIntent());
		MoveState ricochet = new("BOUNCE_MOVE", ExecuteRicochetBarrageAsync, new MultiAttackIntent(RicochetDmg, ComputeRicochetCount));

		spin.FollowUpState = slam;
		slam.FollowUpState = ricochet;
		ricochet.FollowUpState = spin;

		return new MonsterMoveStateMachine([spin, slam, ricochet], spin);
	}

	public override async Task AfterAddedToRoom()
	{
		var ctx = new ThrowingPlayerChoiceContext();
		await PowerCmd.Apply<BarrageBlockadePower>(ctx, Creature, 1m, Creature, null);
		await PowerCmd.Apply<PlayTimePower>(ctx, Creature, 1m, Creature, null);
		Creature.Died += HandlePlumDefeat;
	}

	private PlumSpriteActor ResolveActor() =>
		NCombatRoom.Instance.GetCreatureNode(Creature).Visuals.GetNode<Node2D>("%Visuals").GetNode<PlumSpriteActor>("Control");

	private void HandlePlumDefeat(Creature _)
	{
		ResolveActor().AnimationPlayer.Play("Death");
		Creature.Died -= HandlePlumDefeat;
	}

	private async Task ExecuteSpinSprayAsync(IReadOnlyList<Creature> _)
	{
		PlumSpriteActor actor = ResolveActor();
		actor.ResetCompletionSource();
		actor.AnimationPlayer.Play("Attack1");
		await actor.WaitUntilSpecificEventTriggered("Shoot");
		await DamageCmd.Attack(SpinDmg).WithHitCount(SpinHits).FromMonster(this).WithNoAttackerAnim().Execute(null);
	}

	private async Task ExecutePlumSlamAsync(IReadOnlyList<Creature> targets)
	{
		PlumSpriteActor actor = ResolveActor();
		actor.ResetCompletionSource();
		actor.AnimationPlayer.Play("Attack2");
		await actor.WaitUntilSpecificEventTriggered("Shoot");
		await DamageCmd.Attack(SlamDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<FrailPower>(new ThrowingPlayerChoiceContext(), targets, SlamFrail, Creature, null);
	}

	private async Task ExecuteRicochetBarrageAsync(IReadOnlyList<Creature> _)
	{
		PlumSpriteActor actor = ResolveActor();
		actor.ResetCompletionSource();
		actor.AnimationPlayer.Play("Attack3");
		await actor.WaitUntilSpecificEventTriggered("Shoot");
		await DamageCmd.Attack(RicochetDmg).WithHitCount(ComputeRicochetCount()).FromMonster(this).WithNoAttackerAnim().Execute(null);
	}
}
