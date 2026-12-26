using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Monsters;

/// <summary>
/// Act 2 Boss: The Siren (塞壬) — Repentance wiki-faithful rework:
/// - 420 HP (Ascension 460 HP), balanced for Act 2 alongside The Heretic.
/// - Familiar Charm / Recall: charms up to 3 player pets (or summons 3 orbiting Siren Helpers) placed cleanly around Siren.
/// - Orbiting Escort Ward (SirenEscortWardPower): each living helper reduces damage taken by Siren by 15% (up to 45%)
///   and grants 4 Block at enemy turn end; slaying a charmed helper immediately returns the player's familiar.
/// - Music Notes (Attack2): curving violet-pink Repentance music notes (6/7×3 + Weak + buffers helpers).
/// - Cluster Swipe (THROW_MOVE): hurls all living helpers into the player (10/12 × alive helpers + blood explosion + Vulnerable,
///   and returns any charmed familiars); falls back to Blood Fan Slash (4/5×5) if player cleared all helpers.
/// - Banshee Scream (Attack1): expanding crimson sonic rings + splitting volley (4/5×4 + 2 Vulnerable + +2 Str + 15/18 Block).
/// - Black-Smoke Submerge (Teleport -> TeleportEnd + Tween Lunge Slash): 1-turn 50% Attack reduction (SirenSubmergedPower)
///   + black creep Weak/Frail + 16/20 Block, followed by a leaping 5-hit blood fan slash (5/6×5).
/// - Death: dissolves into Siren's Skull (904.001_siren skull.xml); players carrying Bombs trigger the Forgotten Lullaby skull bonus!
/// </summary>
public class Siren : MonsterModel
{
	private sealed class MinionBinding
	{
		public Creature? Host { get; set; }
		public int SlotIndex { get; init; }
		public Dictionary<Player, Creature> BoundCompanions { get; } = new();
	}

	public const int BaseHp = 420;
	public const int HighAscHp = 460;

	private const int MaxEscorts = 3;
	private const int NotesHits = 3;
	private const int SlashHits = 5;
	private const int ScreamHits = 4;

	private static readonly Vector2[] HelperOffsets =
	[
		new(-210f, -25f),
		new(-145f, -185f),
		new(165f, -135f)
	];

	private static readonly string[] ChorusSfx =
	[
		"res://BindingOfTheSpire/audio/sfx/boss_siren_sing_1.wav",
		"res://BindingOfTheSpire/audio/sfx/boss_siren_sing_2.wav",
		"res://BindingOfTheSpire/audio/sfx/boss_siren_sing_3.wav"
	];

	private static readonly string[] ShriekSfx =
	[
		"res://BindingOfTheSpire/audio/sfx/boss_siren_scream_attack_1.wav",
		"res://BindingOfTheSpire/audio/sfx/boss_siren_scream_attack_2.wav",
		"res://BindingOfTheSpire/audio/sfx/boss_siren_scream_attack_3.wav"
	];

	private readonly List<MinionBinding> _bindings = [];

	private SongstressSpriteActor? _bodyActor;
	private SongstressSkullActor? _relicSkull;
	private AnimationPlayer? _cachedPlayer;
	private Vector2 _homePosition;
	private bool _hasHomePosition;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/siren_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();
	public override float DeathAnimLengthOverride => 1.4f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;

	private int NotesHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 7, 6);
	private int ThrowDamagePerHelper => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 12, 10);
	private int SlashHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 5, 4);
	private int LungeSlashHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 6, 5);
	private int ScreamHitDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 5, 4);
	private int ScreamBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 18, 15);
	private int SubmergeBlock => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 20, 16);

	private static PlayerChoiceContext DefaultCtx => new ThrowingPlayerChoiceContext();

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

	private AnimationPlayer? BodyPlayer
	{
		get
		{
			if (_cachedPlayer != null && GodotObject.IsInstanceValid(_cachedPlayer))
			{
				return _cachedPlayer;
			}
			try
			{
				_cachedPlayer = ResolveNode()?.Visuals
					?.GetNodeOrNull<SongstressSpriteActor>("Visuals/Main")
					?.GetNodeOrNull<AnimationPlayer>("MainAnimationPlayer");
			}
			catch
			{
				_cachedPlayer = null;
			}
			return _cachedPlayer;
		}
	}

	public override Task AfterAddedToRoom()
	{
		_bindings.Clear();
		for (int i = 0; i < MaxEscorts; i++)
		{
			_bindings.Add(new MinionBinding { SlotIndex = i });
		}

		Creature.Died += HandleBossDefeated;

		try
		{
			NCreature? node = ResolveNode();
			if (node != null)
			{
				_homePosition = node.Position;
				_hasHomePosition = true;
				Node2D? root = node.Visuals?.GetNodeOrNull<Node2D>("%Visuals");
				_bodyActor = root?.GetNodeOrNull<SongstressSpriteActor>("Main");
				_relicSkull = root?.GetNodeOrNull<SongstressSkullActor>("Skull");
				if (_relicSkull != null && GodotObject.IsInstanceValid(_relicSkull))
				{
					_relicSkull.Visible = false;
				}
			}
		}
		catch
		{
		}

		return Task.CompletedTask;
	}

	public override void BeforeRemovedFromRoom()
	{
		if (Creature != null)
		{
			Creature.Died -= HandleBossDefeated;
		}
	}

	private void HandleBossDefeated(Creature _)
	{
		Creature.Died -= HandleBossDefeated;
		TaskHelper.RunSafely(HandleDeathSequenceAsync());
	}

	private async Task HandleDeathSequenceAsync()
	{
		try
		{
			SetBodyAlpha(1f);

			// Return any remaining charmed familiars immediately on Siren's death
			foreach (MinionBinding binding in _bindings.ToList())
			{
				if (binding.BoundCompanions.Count > 0)
				{
					await ReturnCompanionsAsync(binding);
				}
			}

			// Trigger Siren's Skull death reveal
			if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
			{
				_bodyActor.ResetCompletionSource();
				TriggerBodyClip("Death");
				await _bodyActor.WaitUntilSpecificEventTriggered("End", 2.0f);
				if (GodotObject.IsInstanceValid(_bodyActor))
				{
					_bodyActor.Visible = false;
				}
			}

			if (_relicSkull != null && GodotObject.IsInstanceValid(_relicSkull))
			{
				IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/904.001_siren skull.xml", _relicSkull, "SkullAnimationPlayer");
				_relicSkull.Visible = true;
				_relicSkull.AnimationPlayer.Play("Appear");
			}

			// Repentance Easter Egg: bombing Siren's Skull rewards bonus treasure!
			await TryGrantSkullBombEasterEggAsync();
		}
		catch (Exception ex)
		{
			Log.Warn($"[Siren] HandleDeathSequenceAsync warning: {ex.Message}");
		}
	}

	private async Task TryGrantSkullBombEasterEggAsync()
	{
		if (CombatState == null)
		{
			return;
		}

		bool triggered = false;
		foreach (Player player in CombatState.Players)
		{
			if (player?.Creature == null || !player.Creature.IsAlive)
			{
				continue;
			}
			if (BombCmd.GetBombs(player) <= 0)
			{
				continue;
			}

			if (!triggered)
			{
				triggered = true;
				SirenVfxHelper.PlayHelperCrashBurst(SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)));
				IsaacBannerOverlay.Show("SIREN'S SKULL!", 2.2f);
			}

			await PlayerCmd.GainGold(35m, player);

			List<ConsumableDefinition> pool = ConsumableRegistry.All.ToList();
			if (pool.Count > 0)
			{
				ConsumableDefinition picked = pool[player.PlayerRng.Rewards.NextInt(pool.Count)];
				if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
				{
					await ConsumableManager.TryGrantConsumableAsync(player, mut);
				}
			}
		}
	}

	private bool PartyHasCharmablePet() =>
		CombatState?.Players.Any(p =>
			p?.PlayerCombatState?.Pets.Any(pet => pet is { IsAlive: true, Monster: not null }) == true) == true;

	private bool HasLivingEscort() => _bindings.Any(b => b.Host is { IsAlive: true });

	private List<Creature> ActiveEscorts() =>
		_bindings.Where(b => b.Host is { IsAlive: true }).Select(b => b.Host!).ToList();

	private int CurrentThrowRepeatCount() => Math.Max(1, ActiveEscorts().Count);

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState singCharm = new("SING_MOVE", ExecuteChorusCharmAsync, new SummonIntent(), new BuffIntent());
		MoveState recallSummon = new("SUMMON_MOVE", ExecuteRecallSummonAsync, new SummonIntent(), new BuffIntent());

		MoveState musicNotes = new(
			"NOTES_MOVE",
			ExecuteMusicNotesAsync,
			new MultiAttackIntent(NotesHitDamage, NotesHits),
			new DebuffIntent(),
			new BuffIntent());

		MoveState throwHelpers = new(
			"THROW_MOVE",
			ExecuteClusterThrowAsync,
			new MultiAttackIntent(ThrowDamagePerHelper, CurrentThrowRepeatCount),
			new DebuffIntent());

		MoveState slashFan = new(
			"BARRAGE_MOVE",
			ExecuteSlashFanAsync,
			new MultiAttackIntent(SlashHitDamage, SlashHits));

		MoveState bansheeScream = new(
			"WAIL_MOVE",
			ExecuteBansheeScreamAsync,
			new MultiAttackIntent(ScreamHitDamage, ScreamHits),
			new DebuffIntent(strong: true),
			new BuffIntent(),
			new DefendIntent());

		MoveState submerge = new(
			"INTANGIBLE_MOVE",
			ExecuteSubmergeAsync,
			new DefendIntent(),
			new BuffIntent(),
			new DebuffIntent());

		MoveState lungeSlash = new(
			"BARRAGE_TELEPORT_MOVE",
			ExecuteLungeSlashAsync,
			new MultiAttackIntent(LungeSlashHitDamage, SlashHits));

		ConditionalBranchState opener = new("SIREN_STEP_1");
		opener.AddState(singCharm, PartyHasCharmablePet);
		opener.AddState(recallSummon, () => true);

		ConditionalBranchState turn3Branch = new("SIREN_STEP_3");
		turn3Branch.AddState(throwHelpers, HasLivingEscort);
		turn3Branch.AddState(slashFan, () => true);

		singCharm.FollowUpState = musicNotes;
		recallSummon.FollowUpState = musicNotes;
		musicNotes.FollowUpState = turn3Branch;
		throwHelpers.FollowUpState = bansheeScream;
		slashFan.FollowUpState = bansheeScream;
		bansheeScream.FollowUpState = submerge;
		submerge.FollowUpState = lungeSlash;
		lungeSlash.FollowUpState = opener;

		MonsterState[] graph =
		[
			singCharm, recallSummon, musicNotes, throwHelpers,
			slashFan, bansheeScream, submerge, lungeSlash,
			opener, turn3Branch
		];
		return new MonsterMoveStateMachine(graph, opener);
	}

	// =========================================================================
	// Move 1: Charm Familiars / Recall Siren Helpers + Orbiting Escort Ward
	// =========================================================================

	private async Task ExecuteRecallSummonAsync(IReadOnlyList<Creature> targets)
	{
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Recall");
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.2f);
		}

		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_minionsblacksmoke.wav", 0.78f);
		SirenVfxHelper.PlayBlackSmokeBurst(SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)));
		await FillEscortSlotsAsync(charmPlayerPets: false);
		await SyncEscortWardPowerAsync();

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.5f);
		}
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteChorusCharmAsync(IReadOnlyList<Creature> targets)
	{
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack2BStart");
			AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_singingattack.wav", 0.70f);
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.2f);
		}

		PlayRandomSfx(ChorusSfx, 0.72f);
		SirenVfxHelper.PlayMusicNotesVolley(
			SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)),
			GetTargetCenters(targets),
			notesPerTarget: 3);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.6f);
			TriggerBodyClip("Attack2BLoop");
		}

		await Cmd.Wait(0.55f);
		await FillEscortSlotsAsync(charmPlayerPets: true);
		await SyncEscortWardPowerAsync();

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack2BEnd");
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.2f);
		}
		TriggerBodyClip("Idle");
	}

	// =========================================================================
	// Move 2: Curving Music Notes Volley (Attack2) + Helper Buff & Throw Warning
	// =========================================================================

	private async Task ExecuteMusicNotesAsync(IReadOnlyList<Creature> targets)
	{
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack2Start");
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.2f);
		}

		PlayRandomSfx(ChorusSfx, 0.75f);
		SirenVfxHelper.PlayMusicNotesVolley(
			SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)),
			GetTargetCenters(targets),
			notesPerTarget: 4);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.5f);
			TriggerBodyClip("Attack2Loop");
		}

		await Cmd.Wait(0.24f);
		await DamageCmd.Attack(NotesHitDamage).WithHitCount(NotesHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (CombatState != null)
		{
			foreach (Player p in CombatState.Players)
			{
				if (p?.Creature != null && p.Creature.IsAlive)
				{
					await PowerCmd.Apply<WeakPower>(DefaultCtx, p.Creature, 1m, Creature, null);
				}
			}
		}

		List<Creature> escorts = ActiveEscorts();
		if (escorts.Count > 0)
		{
			await PowerCmd.Apply<StrengthPower>(DefaultCtx, escorts, 1m, Creature, null);
			foreach (SirenHelper helper in escorts.Select(c => c.Monster).OfType<SirenHelper>())
			{
				helper.BlowNextTurn = true;
			}
		}

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack2End");
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.2f);
		}
		TriggerBodyClip("Idle");
	}

	// =========================================================================
	// Move 3A: Cluster Swipe — Hurl All Living Helpers into Player (Blood Burst!)
	// =========================================================================

	private async Task ExecuteClusterThrowAsync(IReadOnlyList<Creature> targets)
	{
		List<MinionBinding> living = _bindings.Where(b => b.Host is { IsAlive: true }).ToList();
		if (living.Count == 0)
		{
			await ExecuteSlashFanAsync(targets);
			return;
		}

		List<Vector2> targetCenters = GetTargetCenters(targets);
		Vector2 impactPos = targetCenters.Count > 0 ? targetCenters[0] : new Vector2(520f, 540f);

		await TweenSirenOffsetAsync(new Vector2(-130f, -15f), 0.18f);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("SlashLeft");
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.0f);
		}

		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_lungeattack.wav", 0.78f);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("Shoot", 0.8f);
		}

		// Visually hurl every living helper directly into the player
		if (!TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance != null)
		{
			Tween launchTween = NCombatRoom.Instance.CreateTween()
				.SetEase(Tween.EaseType.In)
				.SetTrans(Tween.TransitionType.Cubic)
				.SetParallel();
			foreach (MinionBinding entry in living)
			{
				NCreature? view = NCombatRoom.Instance.GetCreatureNode(entry.Host!);
				if (view != null && GodotObject.IsInstanceValid(view))
				{
					launchTween.TweenProperty(view, "global_position", impactPos, 0.32f);
				}
			}
			await Cmd.Wait(0.32f);
		}

		SirenVfxHelper.PlayHelperCrashBurst(impactPos);
		await DamageCmd.Attack(ThrowDamagePerHelper).WithHitCount(living.Count).FromMonster(this).WithNoAttackerAnim().Execute(null);

		int vulnStacks = Math.Min(2, living.Count);
		if (CombatState != null && vulnStacks > 0)
		{
			foreach (Player p in CombatState.Players)
			{
				if (p?.Creature != null && p.Creature.IsAlive)
				{
					await PowerCmd.Apply<VulnerablePower>(DefaultCtx, p.Creature, vulnStacks, Creature, null);
				}
			}
		}

		// Crash destroys all hurled helpers (and safely returns any charmed familiars!)
		foreach (MinionBinding entry in living)
		{
			if (entry.Host != null && entry.Host.IsAlive)
			{
				await CreatureCmd.Kill(entry.Host, force: true);
			}
		}

		await SyncEscortWardPowerAsync();
		await TweenSirenHomeAsync(0.22f);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.0f);
		}
		TriggerBodyClip("Idle");
	}

	// =========================================================================
	// Move 3B: Fallback Blood Fan Slash (when player cleared all helpers)
	// =========================================================================

	private async Task ExecuteSlashFanAsync(IReadOnlyList<Creature> targets)
	{
		await PerformLungeSlashCoreAsync(targets, SlashHitDamage, lungeDistance: 210f);
	}

	// =========================================================================
	// Move 4: Banshee Scream — Expanding Crimson Sonic Rings + Splitting Tears
	// =========================================================================

	private async Task ExecuteBansheeScreamAsync(IReadOnlyList<Creature> targets)
	{
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack1Start");
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.2f);
		}

		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_scream_attack_layer.wav", 0.72f);
		PlayRandomSfx(ShriekSfx, 0.72f);
		VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_scream");
		SirenVfxHelper.PlayCrimsonScreamRing(
			SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)),
			GetTargetCenters(targets));

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.6f);
			TriggerBodyClip("Attack1Loop");
		}

		await DamageCmd.Attack(ScreamHitDamage).WithHitCount(ScreamHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (CombatState != null)
		{
			foreach (Player p in CombatState.Players)
			{
				if (p?.Creature != null && p.Creature.IsAlive)
				{
					await PowerCmd.Apply<VulnerablePower>(DefaultCtx, p.Creature, 2m, Creature, null);
				}
			}
		}

		await PowerCmd.Apply<StrengthPower>(DefaultCtx, Creature, 2m, Creature, null);
		await CreatureCmd.GainBlock(Creature, ScreamBlock, ValueProp.Move, null);

		await Cmd.Wait(0.38f);
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Attack1End");
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.2f);
		}
		TriggerBodyClip("Idle");
	}

	// =========================================================================
	// Move 5 & 6: Black-Smoke Submerge (50% DR) -> Emerge & Lunge 5-Hit Slash
	// =========================================================================

	private async Task ExecuteSubmergeAsync(IReadOnlyList<Creature> targets)
	{
		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("Teleport");
		}

		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_minionsblacksmoke.wav", 0.76f);
		SirenVfxHelper.PlayBlackSmokeBurst(SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)), puffs: 9);

		await PowerCmd.Apply<SirenSubmergedPower>(DefaultCtx, Creature, 1m, Creature, null);
		await CreatureCmd.GainBlock(Creature, SubmergeBlock, ValueProp.Move, null);

		if (CombatState != null)
		{
			foreach (Player p in CombatState.Players)
			{
				if (p?.Creature != null && p.Creature.IsAlive)
				{
					await PowerCmd.Apply<WeakPower>(DefaultCtx, p.Creature, 1m, Creature, null);
					await PowerCmd.Apply<FrailPower>(DefaultCtx, p.Creature, 1m, Creature, null);
				}
			}
		}

		await Cmd.Wait(0.35f);
		SetBodyAlpha(0.35f);
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteLungeSlashAsync(IReadOnlyList<Creature> targets)
	{
		SetBodyAlpha(1f);
		SirenVfxHelper.PlayBlackSmokeBurst(SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1300f, 520f)), puffs: 7);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("TeleportEnd");
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.2f);
		}

		await PerformLungeSlashCoreAsync(targets, LungeSlashHitDamage, lungeDistance: 360f);
	}

	private async Task PerformLungeSlashCoreAsync(IReadOnlyList<Creature> targets, int hitDamage, float lungeDistance)
	{
		await TweenSirenOffsetAsync(new Vector2(-lungeDistance, 0f), 0.20f);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			_bodyActor.ResetCompletionSource();
			TriggerBodyClip("SlashLeft");
			await _bodyActor.WaitUntilSpecificEventTriggered("Sound", 1.0f);
		}

		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_lungeattack.wav", 0.78f);
		SirenVfxHelper.PlayBloodFanVolley(
			SirenVfxHelper.GetCreatureCenter(Creature, new Vector2(1050f, 520f)),
			GetTargetCenters(targets),
			fanCount: SlashHits);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("Shoot", 0.8f);
		}

		await DamageCmd.Attack(hitDamage).WithHitCount(SlashHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		if (_bodyActor != null && GodotObject.IsInstanceValid(_bodyActor))
		{
			await _bodyActor.WaitUntilSpecificEventTriggered("End", 1.0f);
		}

		await TweenSirenHomeAsync(0.24f);
		TriggerBodyClip("Idle");
	}

	// =========================================================================
	// Escort Formation, Safe Pet Charm & Return, Ward Sync
	// =========================================================================

	private async Task FillEscortSlotsAsync(bool charmPlayerPets)
	{
		if (CombatState == null)
		{
			return;
		}

		Dictionary<Player, List<Creature>> perPlayerPool = new();

		foreach (MinionBinding slot in _bindings)
		{
			if (slot.Host is { IsAlive: true })
			{
				continue;
			}

			Creature host = await CreatureCmd.Add<SirenHelper>(CombatState, null);
			slot.Host = host;
			PositionHelperImmediate(host, slot.SlotIndex);

			bool charmedAny = false;
			if (charmPlayerPets)
			{
				foreach (Player p in CombatState.Players)
				{
					if (p?.PlayerCombatState == null)
					{
						continue;
					}

					if (!perPlayerPool.TryGetValue(p, out List<Creature>? pool))
					{
						// Prefer higher-value familiars over Blue Flies, deterministically ordered
						pool = p.PlayerCombatState.Pets
							.Where(pet => pet is { IsAlive: true, Monster: not null })
							.OrderBy(pet => pet.Monster is Fly ? 1 : 0)
							.ThenBy(pet => pet.ModelId.ToString(), StringComparer.Ordinal)
							.ToList();
						perPlayerPool[p] = pool;
					}

					if (pool.Count > 0)
					{
						Creature stolen = pool[0];
						pool.RemoveAt(0);
						slot.BoundCompanions[p] = stolen;
						DetachCharmedCompanion(p, stolen);
						charmedAny = true;
					}
				}
			}

			if (charmedAny)
			{
				TintCharmedHelper(host);
			}

			host.Died += _ => HandleEscortDied(slot);
		}
	}

	private void PositionHelperImmediate(Creature helper, int slotIndex)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance == null)
		{
			return;
		}
		try
		{
			NCreature? bossNode = ResolveNode();
			NCreature? helperNode = NCombatRoom.Instance.GetCreatureNode(helper);
			if (helperNode == null || !GodotObject.IsInstanceValid(helperNode))
			{
				return;
			}
			Vector2 anchor = _hasHomePosition
				? _homePosition
				: (bossNode != null && GodotObject.IsInstanceValid(bossNode) ? bossNode.Position : new Vector2(1280f, 620f));
			Vector2 offset = HelperOffsets[slotIndex % HelperOffsets.Length];
			helperNode.Position = anchor + offset;
		}
		catch
		{
		}
	}

	private static void TintCharmedHelper(Creature helper)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || NCombatRoom.Instance == null)
		{
			return;
		}
		try
		{
			NCreature? node = NCombatRoom.Instance.GetCreatureNode(helper);
			if (node?.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
			{
				node.Visuals.Modulate = new Color(1.0f, 0.72f, 1.0f, 1.0f);
			}
		}
		catch
		{
		}
	}

	private static void DetachCharmedCompanion(Player owner, Creature companion)
	{
		try
		{
			if (companion.CombatState != null)
			{
				AccessTools.Method(typeof(PlayerCombatState), "OnPetDied", [typeof(Creature)])
					?.Invoke(owner.PlayerCombatState, [companion]);
				companion.CombatState.RemoveCreature(companion);
				CombatManager.Instance.RemoveCreature(companion);
			}

			NCreature? companionNode = NCombatRoom.Instance?.GetCreatureNode(companion);
			if (companionNode != null && GodotObject.IsInstanceValid(companionNode))
			{
				NCombatRoom.Instance?.RemoveCreatureNode(companionNode);
				companionNode.GetParent()?.RemoveChild(companionNode);
				companionNode.QueueFreeSafely();
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[Siren] DetachCharmedCompanion warning: {ex.Message}");
		}
	}

	private void HandleEscortDied(MinionBinding binding)
	{
		binding.Host = null;
		TaskHelper.RunSafely(OnEscortClearedAsync(binding));
	}

	private async Task OnEscortClearedAsync(MinionBinding binding)
	{
		if (binding.BoundCompanions.Count > 0)
		{
			await ReturnCompanionsAsync(binding);
		}
		await SyncEscortWardPowerAsync();
	}

	private async Task ReturnCompanionsAsync(MinionBinding slot)
	{
		if (CombatState == null)
		{
			slot.BoundCompanions.Clear();
			return;
		}

		List<KeyValuePair<Player, Creature>> toRestore = slot.BoundCompanions.ToList();
		slot.BoundCompanions.Clear();

		foreach ((Player owner, Creature companion) in toRestore)
		{
			try
			{
				if (owner?.Creature == null || !owner.Creature.IsAlive || companion.Monster == null)
				{
					continue;
				}
				MonsterModel model = companion.Monster;
				AccessTools.Field(typeof(MonsterModel), "_runRng")?.SetValue(model, null);
				AccessTools.Field(typeof(MonsterModel), "_creature")?.SetValue(model, null);
				AccessTools.Field(typeof(MonsterModel), "_moveStateMachine")?.SetValue(model, null);

				Creature restored = CombatState.CreateCreature(model, CombatSide.Player, null);
				await PlayerCmd.AddPet(restored, owner);
				if (restored.Monster != null)
				{
					await restored.Monster.AfterAddedToRoom();
				}
			}
			catch (Exception ex)
			{
				Log.Warn($"[Siren] ReturnCompanionsAsync warning: {ex.Message}");
			}
		}
	}

	private async Task SyncEscortWardPowerAsync()
	{
		if (Creature == null || !Creature.IsAlive)
		{
			return;
		}

		int aliveCount = ActiveEscorts().Count;
		PowerModel? existing = Creature.GetPower<SirenEscortWardPower>();
		if (aliveCount <= 0)
		{
			if (existing != null)
			{
				await PowerCmd.Remove(existing);
			}
			return;
		}

		if (existing == null)
		{
			await PowerCmd.Apply<SirenEscortWardPower>(DefaultCtx, Creature, aliveCount, Creature, null);
		}
		else if (existing.Amount != aliveCount)
		{
			await PowerCmd.ModifyAmount(DefaultCtx, existing, aliveCount - existing.Amount, Creature, null, silent: true);
		}
	}

	// =========================================================================
	// Movement, Visual & Audio Helpers
	// =========================================================================

	private async Task TweenSirenOffsetAsync(Vector2 delta, float duration)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		NCreature? node = ResolveNode();
		if (node == null || !GodotObject.IsInstanceValid(node))
		{
			return;
		}
		if (!_hasHomePosition)
		{
			_homePosition = node.Position;
			_hasHomePosition = true;
		}
		Tween tw = node.CreateTween();
		tw.TweenProperty(node, "position", _homePosition + delta, duration)
			.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
		await Cmd.Wait(duration);
	}

	private async Task TweenSirenHomeAsync(float duration)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || !_hasHomePosition)
		{
			return;
		}
		NCreature? node = ResolveNode();
		if (node == null || !GodotObject.IsInstanceValid(node))
		{
			return;
		}
		Tween tw = node.CreateTween();
		tw.TweenProperty(node, "position", _homePosition, duration)
			.SetEase(Tween.EaseType.InOut).SetTrans(Tween.TransitionType.Sine);
		await Cmd.Wait(duration);
	}

	private void SetBodyAlpha(float alpha)
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		NCreature? node = ResolveNode();
		if (node?.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			Color mod = node.Visuals.Modulate;
			node.Visuals.Modulate = new Color(mod.R, mod.G, mod.B, alpha);
		}
	}

	private List<Vector2> GetTargetCenters(IReadOnlyList<Creature> targets)
	{
		List<Vector2> list = [];
		foreach (Creature t in targets.Where(c => c.IsAlive))
		{
			list.Add(SirenVfxHelper.GetCreatureCenter(t, new Vector2(480f, 520f)));
		}
		if (list.Count == 0)
		{
			list.Add(new Vector2(480f, 520f));
		}
		return list;
	}

	private void PlayRandomSfx(string[] paths, float volume)
	{
		if (paths.Length == 0)
		{
			return;
		}
		int idx = Rng != null ? Rng.NextInt(paths.Length) : 0;
		AudioPlaybackService.Instance.PlaySound(paths[idx], volume);
	}

	private void TriggerBodyClip(string clipName)
	{
		if (BodyPlayer is { } player && player.HasAnimation(clipName))
		{
			player.Play(clipName);
		}
	}
}
