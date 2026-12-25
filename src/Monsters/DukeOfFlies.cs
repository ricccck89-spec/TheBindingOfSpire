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

public class DukeOfFlies : MonsterModel
{
	private const int BaseHp = 76;
	private const int HighAscHp = 84;
	private const int MaxFlies = 2;

	private const int CoughBlock = 4;
	private const int SpitBaseDmg = 5;
	private const int SpitHighDmg = 6;
	private const int BlowHitBaseDmg = 3;
	private const int BlowHitHighDmg = 4;

	private static readonly Vector2[] FlyOffsets =
	[
		new(-230f, -120f),
		new(190f, -125f)
	];

	private bool _justBlewSwarm;

	private int SpitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SpitHighDmg, SpitBaseDmg);
	private int BlowHitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, BlowHitHighDmg, BlowHitBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 0.8f;
	public override bool ShouldFadeAfterDeath => true;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/duke_of_flies_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

	private int LivingFlyCount()
	{
		try
		{
			return CombatState.Enemies.Count(e => e.IsAlive && e.Monster is DukeAttackFly);
		}
		catch
		{
			return 0;
		}
	}

	private int ComputeBlowHits() => Math.Max(1, LivingFlyCount() + 1);

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState cough = new("COUGH_FLIES_MOVE", ExecuteCoughFliesAsync, new SummonIntent(), new DefendIntent());
		MoveState spawnAttack = new("SPAWN_ATTACK_FLY_MOVE", ExecuteSpawnAttackFlyAsync, new SingleAttackIntent(SpitDmg), new SummonIntent());
		MoveState blowSwarm = new("BLOW_SWARM_MOVE", ExecuteBlowSwarmAsync, new MultiAttackIntent(BlowHitDmg, ComputeBlowHits), new BuffIntent());

		ConditionalBranchState branch = new("DUKE_DECIDE_BRANCH");
		branch.AddState(cough, () => LivingFlyCount() == 0);
		branch.AddState(blowSwarm, () => !_justBlewSwarm && LivingFlyCount() >= 2);
		branch.AddState(spawnAttack, () => LivingFlyCount() < MaxFlies);
		branch.AddState(cough, () => _justBlewSwarm);
		branch.AddState(blowSwarm, () => true);

		cough.FollowUpState = branch;
		spawnAttack.FollowUpState = branch;
		blowSwarm.FollowUpState = branch;

		return new MonsterMoveStateMachine([cough, spawnAttack, blowSwarm, branch], cough);
	}

	public override async Task AfterAddedToRoom()
	{
		await PowerCmd.Apply<FlySwarmShieldPower>(Choice, Creature, FlySwarmShieldPower.DefaultBlockPerFly, Creature, null);
		Creature.Died += HandleDeath;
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
		ResolveActor()?.PlayAnim("Death");
		EmbeddedAssetHelper.PlayEmbeddedWav("monstro_splatter.wav", 0.72f, 1.15f);
		Creature.Died -= HandleDeath;
	}

	private void PlaceFlyAtSlot(Creature fly, int slotIndex)
	{
		NCreature? bossNode = ResolveNode();
		NCreature? flyNode = NCombatRoom.Instance?.GetCreatureNode(fly);
		if (bossNode == null || flyNode == null || !GodotObject.IsInstanceValid(flyNode))
		{
			return;
		}
		Vector2 offset = FlyOffsets[slotIndex % FlyOffsets.Length];
		flyNode.GlobalPosition = bossNode.GlobalPosition + offset;
	}

	private async Task SummonFliesAsync(int maxToSummon)
	{
		int existing = LivingFlyCount();
		int count = Math.Min(maxToSummon, Math.Max(0, MaxFlies - existing));
		for (int i = 0; i < count; i++)
		{
			Creature fly = await CreatureCmd.Add<DukeAttackFly>(CombatState, null);
			PlaceFlyAtSlot(fly, existing + i);
		}
	}

	private async Task ExecuteCoughFliesAsync(IReadOnlyList<Creature> _)
	{
		_justBlewSwarm = false;
		IsaacBossAnm2Actor? actor = ResolveActor();
		EmbeddedAssetHelper.PlayEmbeddedWav("duke_cough1.wav", 0.78f);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack01");
			await Cmd.Wait(0.45f);
		}

		await SummonFliesAsync(1);
		await CreatureCmd.GainBlock(Creature, CoughBlock, ValueProp.Move, null);

		actor?.PlayAnim("Walk");
	}

	private async Task ExecuteSpawnAttackFlyAsync(IReadOnlyList<Creature> _)
	{
		_justBlewSwarm = false;
		IsaacBossAnm2Actor? actor = ResolveActor();
		EmbeddedAssetHelper.PlayEmbeddedWav("duke_cough2.wav", 0.78f);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack02");
			await Cmd.Wait(0.45f);
		}

		await SummonFliesAsync(1);
		await DamageCmd.Attack(SpitDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);

		actor?.PlayAnim("Walk");
	}

	private async Task ExecuteBlowSwarmAsync(IReadOnlyList<Creature> targets)
	{
		_justBlewSwarm = true;
		IsaacBossAnm2Actor? actor = ResolveActor();
		EmbeddedAssetHelper.PlayEmbeddedWav("duke_swarm.wav", 0.82f);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack03");
			await Cmd.Wait(0.5f);
		}

		await DamageCmd.Attack(BlowHitDmg).WithHitCount(ComputeBlowHits()).FromMonster(this).WithNoAttackerAnim().Execute(null);

		foreach (Creature fly in CombatState.Enemies.Where(e => e.IsAlive && e.Monster is DukeAttackFly).ToList())
		{
			await PowerCmd.Apply<StrengthPower>(Choice, fly, 1m, Creature, null);
		}

		actor?.PlayAnim("Walk");
	}
}
