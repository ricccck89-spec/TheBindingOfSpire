using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

/// <summary>
/// Act 1 Boss: Bumbino (大乞丐宝) — Repentance wiki-faithful kit &amp; full authentic VFX/SFX:
/// - Left &amp; right alternating swipe punches knocking loose / stealing gold coins (magnetized into Bumbino)
/// - Double slide + Ground Slam releasing big groundbreak, 8 radial rock projectiles &amp; 4 diagonal crackwaves
/// - Butt Bomb toss using exact Pickup_016_Bomb Butt Bomb crop + animated fuse spark + explosion + fart cloud + fart ring + crater
/// - Charge slam with dust/rubble trail crashing into player, opposite rock cluster + 6 ceiling falling rocks, Dizzy 1 turn
/// - At 12 cents collected, drops a random relic from his wiki reward pool and leaves peacefully!
/// </summary>
public class Bumbino : MonsterModel
{
	private const int BaseHp = 258;
	private const int HighAscHp = 285;

	private const int SwipeHitBaseDmg = 5;
	private const int SwipeHitHighDmg = 6;
	private const int SwipeGoldSteal = 6;

	private const int SlamBaseDmg = 14;
	private const int SlamHighDmg = 17;
	private const int SlamBlockBase = 8;
	private const int SlamBlockHigh = 10;

	private const int ButtBombBaseDmg = 12;
	private const int ButtBombHighDmg = 14;

	private const int RamHitBaseDmg = 4;
	private const int RamHitHighDmg = 5;
	private const int RamHits = 3;

	private int _stolenGold;
	private Vector2 _homePosition;
	private bool _hasHomePosition;
	private bool _atPlayerPosition;

	private int SwipeHitDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SwipeHitHighDmg, SwipeHitBaseDmg);
	private int SlamDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, SlamHighDmg, SlamBaseDmg);
	private int SlamBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, SlamBlockHigh, SlamBlockBase);
	private int ButtBombDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ButtBombHighDmg, ButtBombBaseDmg);
	private int RamDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, RamHitHighDmg, RamHitBaseDmg);

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 1.8f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/bumbino_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();

	private static PlayerChoiceContext Choice => new ThrowingPlayerChoiceContext();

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

	private Vector2 GetCreatureCenter(Creature? creature, Vector2 fallback)
	{
		try
		{
			NCreature? node = creature != null ? NCombatRoom.Instance?.GetCreatureNode(creature) : null;
			if (node != null && GodotObject.IsInstanceValid(node))
			{
				return node.VfxSpawnPosition;
			}
		}
		catch
		{
		}
		return fallback;
	}

	private Vector2 GetCreatureFloor(Creature? creature, Vector2 fallback)
	{
		try
		{
			NCreature? node = creature != null ? NCombatRoom.Instance?.GetCreatureNode(creature) : null;
			if (node != null && GodotObject.IsInstanceValid(node))
			{
				return node.GlobalPosition;
			}
		}
		catch
		{
		}
		return fallback;
	}

	private List<Vector2> GetTargetCenters(IReadOnlyList<Creature> targets)
	{
		List<Vector2> result = [];
		foreach (Creature t in targets.Where(t => t.IsAlive))
		{
			result.Add(GetCreatureCenter(t, new Vector2(520f, 520f)));
		}
		if (result.Count == 0)
		{
			Creature? fallback = CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
			if (fallback != null)
			{
				result.Add(GetCreatureCenter(fallback, new Vector2(520f, 520f)));
			}
		}
		return result;
	}

	private void SetFacingFlip(bool flipX)
	{
		Node2D? visuals = ResolveNode()?.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
		if (visuals != null && GodotObject.IsInstanceValid(visuals))
		{
			Vector2 absScale = new Vector2(MathF.Abs(visuals.Scale.X), visuals.Scale.Y);
			visuals.Scale = flipX ? new Vector2(-absScale.X, absScale.Y) : absScale;
		}
	}

	private void CaptureHomePosition()
	{
		NCreature? node = ResolveNode();
		if (node != null && !_hasHomePosition)
		{
			_homePosition = node.Position;
			_hasHomePosition = true;
		}
	}

	private Vector2 ComputeMeleeTargetPosition(NCreature bossNode, IReadOnlyList<Creature> targets)
	{
		Creature? victim = targets.FirstOrDefault(t => t.IsAlive)
			?? CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		NCreature? victimNode = victim != null ? NCombatRoom.Instance?.GetCreatureNode(victim) : null;
		if (victimNode != null && GodotObject.IsInstanceValid(victimNode))
		{
			return new Vector2(victimNode.Position.X + 190f, victimNode.Position.Y);
		}
		return bossNode.Position + new Vector2(-320f, 0f);
	}

	private async Task TweenPositionAsync(NCreature node, Vector2 destination, float duration, Tween.TransitionType trans = Tween.TransitionType.Quad, Tween.EaseType ease = Tween.EaseType.Out, Action? onStep = null)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || !GodotObject.IsInstanceValid(node) || NCombatRoom.Instance == null)
		{
			if (GodotObject.IsInstanceValid(node))
			{
				node.Position = destination;
			}
			return;
		}

		Tween tween = NCombatRoom.Instance.CreateTween().SetTrans(trans).SetEase(ease);
		tween.TweenProperty(node, "position", destination, duration);
		if (onStep != null)
		{
			int lastBucket = -1;
			Tween dustTw = NCombatRoom.Instance.CreateTween();
			dustTw.TweenMethod(Callable.From<float>(u =>
			{
				int bucket = (int)(u * 5f);
				if (bucket != lastBucket)
				{
					lastBucket = bucket;
					onStep();
				}
			}), 0f, 1f, duration);
		}
		await tween.AwaitFinished(NCombatRoom.Instance);
	}

	private async Task ReturnHomeIfNeededAsync(IsaacBossAnm2Actor? actor, bool playWalk = true)
	{
		if (!_atPlayerPosition || !_hasHomePosition)
		{
			return;
		}

		NCreature? node = ResolveNode();
		if (node != null)
		{
			SetFacingFlip(false);
			if (playWalk && actor != null)
			{
				actor.PlayAnim("Walk");
			}
			await TweenPositionAsync(node, _homePosition, 0.55f, Tween.TransitionType.Sine, Tween.EaseType.InOut,
				() => BumbinoVfxHelper.SpawnDustPuff(node.GlobalPosition + new Vector2(-12f, -10f), 1.55f, new Vector2(-35f, -15f)));
		}

		_atPlayerPosition = false;
		actor?.PlayAnim("Idle");
	}

	private bool IsSatisfied => _stolenGold >= BumbinoGreedPower.SatisfiedGoal;

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState swipe = new("SWIPE_MOVE", ExecuteSwipeAsync, new MultiAttackIntent(SwipeHitDmg, 2), new DebuffIntent());
		MoveState slam = new("SLAM_MOVE", ExecuteSlamAsync, new SingleAttackIntent(SlamDmg), new DefendIntent(), new DebuffIntent());
		MoveState buttBomb = new("BUTT_BOMB_MOVE", ExecuteButtBombAsync, new SingleAttackIntent(ButtBombDmg), new DebuffIntent());
		MoveState ram = new("RAM_MOVE", ExecuteRamAsync, new MultiAttackIntent(RamDmg, RamHits));
		MoveState dizzy = new("DIZZY_MOVE", ExecuteDizzyAsync, new StunIntent());
		MoveState escape = new("SATISFIED_ESCAPE_MOVE", ExecuteSatisfiedEscapeAsync, new EscapeIntent());

		ConditionalBranchState afterSwipe = new("BUMBINO_AFTER_SWIPE");
		afterSwipe.AddState(escape, () => IsSatisfied);
		afterSwipe.AddState(slam, () => true);

		ConditionalBranchState afterDizzy = new("BUMBINO_AFTER_DIZZY");
		afterDizzy.AddState(escape, () => IsSatisfied);
		afterDizzy.AddState(swipe, () => true);

		swipe.FollowUpState = afterSwipe;
		slam.FollowUpState = buttBomb;
		buttBomb.FollowUpState = ram;
		ram.FollowUpState = dizzy;
		dizzy.FollowUpState = afterDizzy;
		escape.FollowUpState = escape;

		return new MonsterMoveStateMachine([swipe, slam, buttBomb, ram, dizzy, escape, afterSwipe, afterDizzy], swipe);
	}

	public override async Task AfterAddedToRoom()
	{
		_stolenGold = 0;
		_atPlayerPosition = false;
		_hasHomePosition = false;
		CaptureHomePosition();
		Creature.Died += OnBumbinoDied;
		await PowerCmd.Apply<BumbinoGreedPower>(Choice, Creature, 0m, Creature, null);
	}

	public override void BeforeRemovedFromRoom()
	{
		if (Creature != null)
		{
			Creature.Died -= OnBumbinoDied;
		}
	}

	private void OnBumbinoDied(Creature _)
	{
		int refunded = _stolenGold;
		Vector2 bossCenter = GetCreatureCenter(Creature, new Vector2(1280f, 520f));
		Creature? primaryPlayer = CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		Vector2 playerCenter = GetCreatureCenter(primaryPlayer, new Vector2(460f, 520f));

		EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_BUMBINO_DEATH, 0.72f);
		SetFacingFlip(false);
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Death");
			TaskHelper.RunSafely(PlayDelayedDeathExplosionAsync(actor, bossCenter, playerCenter, refunded));
		}
		else
		{
			BumbinoVfxHelper.PlayDeathExplosionVfx(bossCenter, playerCenter, refunded);
		}
		RefundStolenGold();
		Creature.Died -= OnBumbinoDied;
	}

	private static async Task PlayDelayedDeathExplosionAsync(IsaacBossAnm2Actor actor, Vector2 bossCenter, Vector2 playerCenter, int refunded)
	{
		await actor.WaitUntilSpecificEventTriggered("Explosion", 1.55f);
		BumbinoVfxHelper.PlayDeathExplosionVfx(bossCenter, playerCenter, refunded);
	}

	private void RefundStolenGold()
	{
		if (_stolenGold <= 0)
		{
			return;
		}

		List<Player> alivePlayers = CombatState.Players.Where(p => p.Creature.IsAlive).ToList();
		if (alivePlayers.Count > 0)
		{
			int share = Math.Max(1, _stolenGold / alivePlayers.Count);
			foreach (Player p in alivePlayers)
			{
				p.Gold += share;
			}
		}
		_stolenGold = 0;
	}

	private static RelicModel PickRandomWikiRewardRelic()
	{
		Func<RelicModel>[] pool =
		[
			() => ModelDb.Relic<NumberOne>().ToMutable(),
			() => ModelDb.Relic<YumHeart>().ToMutable(),
			() => ModelDb.Relic<CommonCold>().ToMutable(),
			() => ModelDb.Relic<ButtBombs>().ToMutable(),
			() => ModelDb.Relic<CompoundFracture>().ToMutable(),
			() => ModelDb.Relic<SinusInfection>().ToMutable()
		];
		int idx = MegaCrit.Sts2.Core.Random.Rng.Chaotic.NextInt(pool.Length);
		return pool[idx]();
	}

	private async Task ExecuteSwipeAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		IsaacBossAnm2Actor? actor = ResolveActor();
		await ReturnHomeIfNeededAsync(actor);

		NCreature? bossNode = ResolveNode();
		if (bossNode != null && _hasHomePosition)
		{
			BumbinoVfxHelper.PlayGrowlSfx();
			Vector2 stepPos = new Vector2(Mathf.Lerp(_homePosition.X, ComputeMeleeTargetPosition(bossNode, targets).X, 0.58f), _homePosition.Y);
			actor?.PlayAnim("Walk");
			await TweenPositionAsync(bossNode, stepPos, 0.24f, Tween.TransitionType.Quad, Tween.EaseType.Out,
				() => BumbinoVfxHelper.SpawnDustPuff(bossNode.GlobalPosition + new Vector2(12f, -10f), 1.65f, new Vector2(40f, -12f)));
		}

		// Calculate gold to steal upfront so coins fly out visibly on both swipes
		int gainedThisTurn = 0;
		foreach (Creature target in targets)
		{
			Player? player = target.Player;
			if (player == null || player.Gold <= 0)
			{
				continue;
			}
			int steal = Math.Min(SwipeGoldSteal, player.Gold);
			player.Gold -= steal;
			gainedThisTurn += steal;
		}
		int coinsFirst = gainedThisTurn / 2;
		int coinsSecond = gainedThisTurn - coinsFirst;

		Creature? victim = targets.FirstOrDefault(t => t.IsAlive)
			?? CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		Vector2 bossCenter = GetCreatureCenter(Creature, new Vector2(1200f, 520f));
		Vector2 targetCenter = GetCreatureCenter(victim, new Vector2(520f, 520f));

		// Punch 1 (facing left toward player)
		SetFacingFlip(false);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Swipe");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.55f);
		}
		BumbinoVfxHelper.PlaySwipeHitVfx(bossCenter, targetCenter, mirrored: false, coinsFirst);
		await DamageCmd.Attack(SwipeHitDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await Cmd.Wait(0.20f);

		// Punch 2 (mirrored right backhand swipe)
		SetFacingFlip(true);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Swipe");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.55f);
		}
		BumbinoVfxHelper.PlaySwipeHitVfx(bossCenter, targetCenter, mirrored: true, coinsSecond);
		await DamageCmd.Attack(SwipeHitDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		SetFacingFlip(false);

		if (gainedThisTurn > 0)
		{
			_stolenGold += gainedThisTurn;
			await PowerCmd.Apply<BumbinoGreedPower>(Choice, Creature, gainedThisTurn, Creature, null);
			await PowerCmd.Apply<StrengthPower>(Choice, Creature, 1m, Creature, null);
		}

		if (bossNode != null && _hasHomePosition)
		{
			actor?.PlayAnim("Walk");
			await TweenPositionAsync(bossNode, _homePosition, 0.28f, Tween.TransitionType.Sine, Tween.EaseType.InOut,
				() => BumbinoVfxHelper.SpawnDustPuff(bossNode.GlobalPosition + new Vector2(-10f, -10f), 1.45f, new Vector2(-30f, -12f)));
		}
		actor?.PlayAnim("Idle");
	}

	private async Task ExecuteSlamAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		IsaacBossAnm2Actor? actor = ResolveActor();
		await ReturnHomeIfNeededAsync(actor);

		NCreature? bossNode = ResolveNode();
		if (bossNode != null && _hasHomePosition)
		{
			// Double slide windup with skid dust puffs
			actor?.PlayAnim("Walk");
			await TweenPositionAsync(bossNode, _homePosition + new Vector2(-145f, 0f), 0.16f, Tween.TransitionType.Quad, Tween.EaseType.Out,
				() => BumbinoVfxHelper.SpawnDustPuff(bossNode.GlobalPosition + new Vector2(18f, -10f), 1.85f, new Vector2(55f, -14f)));
			SetFacingFlip(true);
			await TweenPositionAsync(bossNode, _homePosition + new Vector2(85f, 0f), 0.16f, Tween.TransitionType.Quad, Tween.EaseType.Out,
				() => BumbinoVfxHelper.SpawnDustPuff(bossNode.GlobalPosition + new Vector2(-18f, -10f), 1.85f, new Vector2(-55f, -14f)));
			SetFacingFlip(false);

			Vector2 hopPeak = _homePosition + new Vector2(-95f, -110f);
			Vector2 slamPos = _homePosition + new Vector2(-145f, 0f);
			actor?.ResetCompletionSource();
			actor?.PlayAnim("GroundSlam");
			EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_BUMBINO_SLAM, 0.72f);
			await TweenPositionAsync(bossNode, hopPeak, 0.24f, Tween.TransitionType.Quad, Tween.EaseType.Out);
			await TweenPositionAsync(bossNode, slamPos, 0.16f, Tween.TransitionType.Cubic, Tween.EaseType.In);
		}
		else if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("GroundSlam");
			EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_BUMBINO_SLAM, 0.72f);
			await actor.WaitUntilSpecificEventTriggered("Shoot", 1.1f);
		}

		Vector2 slamFloorPos = bossNode?.GlobalPosition ?? new Vector2(1180f, 640f);
		Task slamVfxTask = BumbinoVfxHelper.PlayGroundSlamVfxAsync(slamFloorPos, GetTargetCenters(targets));

		await DamageCmd.Attack(SlamDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await CreatureCmd.GainBlock(Creature, SlamBlock, ValueProp.Move, null);
		await PowerCmd.Apply<FrailPower>(Choice, targets, 1m, Creature, null);
		await slamVfxTask;

		if (bossNode != null && _hasHomePosition)
		{
			await TweenPositionAsync(bossNode, _homePosition, 0.28f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
		}
		actor?.PlayAnim("Idle");
	}

	private async Task ExecuteButtBombAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		IsaacBossAnm2Actor? actor = ResolveActor();
		await ReturnHomeIfNeededAsync(actor);

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("ButtBomb");
			BumbinoVfxHelper.PlayGrowlSfx();
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.7f);
		}

		Creature? victim = targets.FirstOrDefault(t => t.IsAlive)
			?? CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		Vector2 bossCenter = GetCreatureCenter(Creature, new Vector2(1260f, 520f));
		Vector2 targetCenter = GetCreatureCenter(victim, new Vector2(480f, 520f));
		Vector2 targetFloor = GetCreatureFloor(victim, new Vector2(480f, 640f));

		await BumbinoVfxHelper.PlayButtBombVfxAsync(bossCenter, targetCenter, targetFloor);
		await DamageCmd.Attack(ButtBombDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<WeakPower>(Choice, targets, 1m, Creature, null);

		if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("End", 0.9f);
			actor.PlayAnim("Idle");
		}
	}

	private async Task ExecuteRamAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		IsaacBossAnm2Actor? actor = ResolveActor();
		await ReturnHomeIfNeededAsync(actor);

		NCreature? bossNode = ResolveNode();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("DownCharge");
			EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_BUMBINO_RAM, 0.72f);
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.45f);
		}

		if (bossNode != null)
		{
			Vector2 targetPos = ComputeMeleeTargetPosition(bossNode, targets);
			await TweenPositionAsync(bossNode, targetPos, 0.34f, Tween.TransitionType.Cubic, Tween.EaseType.In,
				() => BumbinoVfxHelper.SpawnChargeDustTrail(bossNode.GlobalPosition));
			_atPlayerPosition = true;
		}

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("WallImpact");
		}

		Vector2 impactFloorPos = bossNode?.GlobalPosition ?? new Vector2(680f, 640f);
		Task rocksTask = BumbinoVfxHelper.PlayWallImpactAndFallingRocksAsync(impactFloorPos, GetTargetCenters(targets));

		await DamageCmd.Attack(RamDmg).WithHitCount(RamHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("End", 0.85f);
			actor.PlayAnim("Dizzy");
		}

		await PowerCmd.Apply<VulnerablePower>(Choice, Creature, 1m, Creature, null);
		BumbinoVfxHelper.PlayDizzySfx();
		await rocksTask;
	}

	private async Task ExecuteDizzyAsync(IReadOnlyList<Creature> _)
	{
		IsaacBossAnm2Actor? actor = ResolveActor();
		NCreature? bossNode = ResolveNode();
		BumbinoVfxHelper.PlayDizzySfx();
		if (actor != null)
		{
			actor.PlayAnim("Dizzy");
			await Cmd.Wait(0.85f);
			actor.ResetCompletionSource();
			actor.PlayAnim("ShakeOff");
			BumbinoVfxHelper.PlaySnapOutSfx();
			if (bossNode != null)
			{
				Vector2 floor = bossNode.GlobalPosition;
				BumbinoVfxHelper.SpawnDustPuff(floor + new Vector2(-45f, -75f), 1.9f, new Vector2(-65f, -20f));
				BumbinoVfxHelper.SpawnDustPuff(floor + new Vector2(45f, -75f), 1.9f, new Vector2(65f, -20f));
			}
			await actor.WaitUntilSpecificEventTriggered("End", 1.1f);
		}

		await ReturnHomeIfNeededAsync(actor, playWalk: true);
	}

	private async Task ExecuteSatisfiedEscapeAsync(IReadOnlyList<Creature> _)
	{
		IsaacBossAnm2Actor? actor = ResolveActor();
		await ReturnHomeIfNeededAsync(actor, playWalk: true);

		NCreature? creatureNode = ResolveNode();
		creatureNode?.SetIsInteractable(on: false, changeVisibilityImmediately: false);

		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("ItemSpawn");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.8f);
			BumbinoVfxHelper.PlayItemSpawnCelebrationVfx(GetCreatureCenter(Creature, new Vector2(1260f, 520f)));
			await actor.WaitUntilSpecificEventTriggered("End", 2.0f);
		}
		else
		{
			BumbinoVfxHelper.PlayItemSpawnCelebrationVfx(GetCreatureCenter(Creature, new Vector2(1260f, 520f)));
		}

		RefundStolenGold();
		await CreatureCmd.Escape(Creature);

		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState?.CurrentRoom is CombatRoom combatRoom)
		{
			foreach (Player player in runState.Players)
			{
				combatRoom.AddExtraReward(player, new RelicReward(PickRandomWikiRewardRelic(), player));
			}
		}
	}
}
