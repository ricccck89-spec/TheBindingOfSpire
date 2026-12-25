using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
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
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

public class Siren : MonsterModel
{
	private sealed class MinionBinding
	{
		public Creature? Host { get; set; }
		public string SlotTag { get; init; } = string.Empty;
		public Dictionary<Player, Creature> BoundCompanions { get; } = new();
	}

	public const int MaxHpValue = 666;

	private const int VolleyDmg = 3;
	private const int VolleyHits = 5;
	private const int ShriekDmg = 1;
	private const int ShriekHits = 9;
	private const int ShriekShackles = 6;
	private const int ShriekArmor = 20;
	private const int HurlDmg = 12;
	private const int VeilStacks = 2;

	private static readonly string[] FormationSlots = ["Slot0", "Slot1", "Slot2"];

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

	private readonly Dictionary<RelicModel, MonsterModel> _stealableMap = new();
	private readonly List<MinionBinding> _bindings = [];

	private SongstressSpriteActor _bodyActor = null!;
	private SongstressSkullActor _relicSkull = null!;
	private AnimationPlayer? _cachedPlayer;

	public override int MinInitialHp => MaxHpValue;
	public override int MaxInitialHp => MaxHpValue;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/siren_procedural";
	public override IEnumerable<string> AssetPaths => Array.Empty<string>();
	public override float DeathAnimLengthOverride => 1.2f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;

	private static PlayerChoiceContext DefaultCtx => new ThrowingPlayerChoiceContext();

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
				NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Creature);
				_cachedPlayer = node?.Visuals
					.GetNode<SongstressSpriteActor>("Visuals/Main")?
					.GetNode<AnimationPlayer>("MainAnimationPlayer");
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
		_stealableMap[ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.Byrdpip>()] = ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.Byrdpip>();
		_stealableMap[ModelDb.Relic<MegaCrit.Sts2.Core.Models.Relics.PaelsLegion>()] = ModelDb.Monster<MegaCrit.Sts2.Core.Models.Monsters.PaelsLegion>();
		_stealableMap[ModelDb.Relic<BloodPuppy>()] = ModelDb.Monster<BloodPuppyPet>();
		_stealableMap[ModelDb.Relic<Relics.GuppysHairball>()] = ModelDb.Monster<Pets.GuppysHairball>();
		_stealableMap[ModelDb.Relic<Relics.PunchingBag>()] = ModelDb.Monster<Pets.PunchingBag>();
		_stealableMap[ModelDb.Relic<Relics.RottenBaby>()] = ModelDb.Monster<Pets.RottenBaby>();

		Creature.Died += HandleBossDefeated;

		Node2D root = NCombatRoom.Instance.GetCreatureNode(Creature).Visuals.GetNode<Node2D>("%Visuals");
		_bodyActor = root.GetNode<SongstressSpriteActor>("Main");
		_relicSkull = root.GetNode<SongstressSkullActor>("Skull");
		_relicSkull.Visible = false;

		foreach (string slot in FormationSlots)
		{
			_bindings.Add(new MinionBinding { SlotTag = slot });
		}

		return Task.CompletedTask;
	}

	private void HandleBossDefeated(Creature _) => TaskHelper.RunSafely(PlaySkullRevealAsync());

	private async Task PlaySkullRevealAsync()
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Death");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		_bodyActor.Visible = false;
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/904.001_siren skull.xml", _relicSkull, "SkullAnimationPlayer");
		_relicSkull.Visible = true;
		_relicSkull.AnimationPlayer.Play("Appear");
		Creature.Died -= HandleBossDefeated;
	}

	private bool PartyCarriesStealableRelic() =>
		Creature.CombatState.Players.Any(p =>
		{
			HashSet<ModelId> owned = p.Relics.Select(r => r.Id).ToHashSet();
			return _stealableMap.Keys.Any(k => owned.Contains(k.Id));
		});

	private bool HasLivingEscort() => _bindings.Any(b => b.Host is { IsAlive: true });

	private List<Creature> ActiveEscorts() =>
		_bindings.Where(b => b.Host is { IsAlive: true }).Select(b => b.Host!).ToList();

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState enchantStep = new("SING_MOVE", ExecuteChorusEnchantAsync, new SummonIntent());
		MoveState conjureStep = new("SUMMON_MOVE", ExecuteConjureEscortsAsync, new SummonIntent());
		MoveState rallyOne = new("BUFF_MOVE", ExecuteInitialRallyAsync, new BuffIntent());
		MoveState rallyTwo = new("BUFF_MOVE_2", ExecuteVolatileRallyAsync, new BuffIntent());
		MoveState volleyOne = new("BARRAGE_MOVE", ExecuteSlashVolleyAsync, new MultiAttackIntent(VolleyDmg, VolleyHits));
		MoveState volleyTwo = new("BARRAGE_MOVE_2", ExecuteSlashVolleyAsync, new MultiAttackIntent(VolleyDmg, VolleyHits));
		MoveState warpVolley = new("BARRAGE_TELEPORT_MOVE", ExecuteBlinkVolleyAsync, new MultiAttackIntent(VolleyDmg, VolleyHits));
		MoveState hurlStep = new("THROW_MOVE", ExecuteHurlEscortsAsync, new UnknownIntent());
		MoveState phaseStep = new("INTANGIBLE_MOVE", ExecutePhaseShiftAsync, new BuffIntent(), new DebuffIntent());
		MoveState shriekStep = new("WAIL_MOVE", ExecuteAbyssalShriekAsync, new MultiAttackIntent(ShriekDmg, ShriekHits), new DebuffIntent(strong: true), new DefendIntent());

		ConditionalBranchState opener = new("SIREN_STEP_1");
		opener.AddState(enchantStep, PartyCarriesStealableRelic);
		opener.AddState(conjureStep, () => true);

		ConditionalBranchState midPhase = new("SIREN_STEP_3");
		midPhase.AddState(rallyTwo, HasLivingEscort);
		midPhase.AddState(volleyOne, () => true);

		ConditionalBranchState latePhase = new("SIREN_STEP_4");
		latePhase.AddState(hurlStep, HasLivingEscort);
		latePhase.AddState(volleyTwo, () => true);

		enchantStep.FollowUpState = rallyOne;
		conjureStep.FollowUpState = rallyOne;
		rallyOne.FollowUpState = midPhase;
		rallyTwo.FollowUpState = latePhase;
		volleyOne.FollowUpState = latePhase;
		hurlStep.FollowUpState = phaseStep;
		volleyTwo.FollowUpState = phaseStep;
		phaseStep.FollowUpState = warpVolley;
		warpVolley.FollowUpState = shriekStep;
		shriekStep.FollowUpState = opener;

		MonsterState[] graph =
		[
			enchantStep, conjureStep, rallyOne, rallyTwo,
			volleyOne, volleyTwo, warpVolley, hurlStep,
			phaseStep, shriekStep, opener, midPhase, latePhase
		];
		return new MonsterMoveStateMachine(graph, opener);
	}

	private async Task FillFormationSlotsAsync()
	{
		foreach (string slot in FormationSlots)
		{
			if (_bindings.Any(b => b.SlotTag == slot && b.Host is { IsAlive: true }))
			{
				continue;
			}

			Creature minion = await CreatureCmd.Add<SirenHelper>(CombatState, null);
			MinionBinding binding = new() { Host = minion, SlotTag = slot };
			minion.Died += _ => ReleaseBinding(binding);
			_bindings.RemoveAll(b => b.SlotTag == slot);
			_bindings.Add(binding);
		}
	}

	private void ReleaseBinding(MinionBinding binding)
	{
		binding.Host = null;
		if (binding.BoundCompanions.Count == 0)
		{
			return;
		}

		foreach (Creature companion in binding.BoundCompanions.Values)
		{
			Log.Info($"Escort {binding.SlotTag} cleared; returning companion {companion.Name}.");
		}

		TaskHelper.RunSafely(ReturnCompanionsAsync(binding));
	}

	private async Task ExecuteConjureEscortsAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Recall");
		await _bodyActor.WaitUntilSpecificEventTriggered("Sound");
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_minionsblacksmoke.wav", 0.8f);
		await FillFormationSlotsAsync();
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteChorusEnchantAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Attack2BStart");
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_singingattack.wav", 0.7f);
		await _bodyActor.WaitUntilSpecificEventTriggered("Sound");
		AudioPlaybackService.Instance.PlaySound(ChorusSfx[MegaCrit.Sts2.Core.Random.Rng.Chaotic.NextInt(ChorusSfx.Length)], 0.7f);
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Attack2BLoop");
		await Cmd.Wait(1.5f);
		await CapturePlayerCompanionsAsync();
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Attack2BEnd");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteInitialRallyAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("HoverStart");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("HoverLoop");

		List<Creature> allies = ActiveEscorts();
		allies.Add(Creature);
		await PowerCmd.Apply<StrengthPower>(DefaultCtx, allies, 1m, Creature, null);
	}

	private async Task ExecuteVolatileRallyAsync(IReadOnlyList<Creature> targets)
	{
		List<Creature> allies = ActiveEscorts();
		allies.Add(Creature);
		await PowerCmd.Apply<StrengthPower>(DefaultCtx, allies, 1m, Creature, null);

		foreach (SirenHelper escort in allies.Where(c => c.IsMonster).Select(c => c.Monster).OfType<SirenHelper>())
		{
			escort.BlowNextTurn = true;
		}
	}

	private async Task ExecuteSlashVolleyAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("SlashLeft");
		await _bodyActor.WaitUntilSpecificEventTriggered("Sound");
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_lungeattack.wav", 0.7f);
		await _bodyActor.WaitUntilSpecificEventTriggered("Shoot");
		await DamageCmd.Attack(VolleyDmg).WithHitCount(VolleyHits).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteBlinkVolleyAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("TeleportEnd");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		await ExecuteSlashVolleyAsync(targets);
		await ClearPartySlowAsync();
	}

	private async Task ExecuteAbyssalShriekAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Attack1Start");
		await _bodyActor.WaitUntilSpecificEventTriggered("Sound");
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_scream_attack_layer.wav", 0.7f);
		AudioPlaybackService.Instance.PlaySound(ShriekSfx[MegaCrit.Sts2.Core.Random.Rng.Chaotic.NextInt(ShriekSfx.Length)], 0.7f);
		VfxCmd.PlayOnCreatureCenter(Creature, "vfx/vfx_scream");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");

		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Attack1Loop");
		await DamageCmd.Attack(ShriekDmg).WithHitCount(ShriekHits).FromMonster(this).WithNoAttackerAnim().Execute(null);

		foreach (Player p in Creature.CombatState.Players)
		{
			await PowerCmd.Apply<DarkShacklesPower>(DefaultCtx, p.Creature, ShriekShackles, Creature, null);
		}

		await CreatureCmd.GainBlock(Creature, ShriekArmor, ValueProp.Move, null);
		await Cmd.Wait(1.7f);

		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Attack1End");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Idle");
	}

	private async Task ExecuteHurlEscortsAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("HoverEnd");
		await _bodyActor.WaitUntilSpecificEventTriggered("End");

		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("SlashLeft");
		await _bodyActor.WaitUntilSpecificEventTriggered("Sound");
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_siren_lungeattack.wav", 0.7f);
		await _bodyActor.WaitUntilSpecificEventTriggered("Shoot");
		_bodyActor.ResetCompletionSource();

		List<MinionBinding> living = _bindings.Where(b => b.Host is { IsAlive: true }).ToList();
		Tween launchTween = NCombatRoom.Instance.CreateTween()
			.SetEase(Tween.EaseType.In)
			.SetTrans(Tween.TransitionType.Linear)
			.SetParallel();

		foreach (MinionBinding entry in living)
		{
			NCreature? view = NCombatRoom.Instance.GetCreatureNode(entry.Host!);
			if (view != null)
			{
				float targetX = -view.Visuals.Bounds.Size.X - view.Visuals.GlobalPosition.X;
				launchTween.TweenProperty(view, "global_position:x", targetX, 0.6f);
			}
		}

		foreach (MinionBinding entry in living)
		{
			await DamageCmd.Attack(HurlDmg).FromMonster(entry.Host!.Monster).WithNoAttackerAnim().Execute(null);
			await CreatureCmd.Kill(entry.Host);
		}

		await _bodyActor.WaitUntilSpecificEventTriggered("End");
		TriggerBodyClip("Idle");
	}

	private async Task ExecutePhaseShiftAsync(IReadOnlyList<Creature> targets)
	{
		_bodyActor.ResetCompletionSource();
		TriggerBodyClip("Teleport");
		await PowerCmd.Apply<IntangiblePower>(DefaultCtx, Creature, VeilStacks, Creature, null);
		foreach (Player p in Creature.CombatState.Players)
		{
			await PowerCmd.Apply<SlowPower>(DefaultCtx, p.Creature, 1m, Creature, null);
		}
	}

	private async Task CapturePlayerCompanionsAsync()
	{
		List<MinionBinding> vacant = _bindings.Where(b => b.Host is not { IsAlive: true }).ToList();
		List<MinionBinding> populated = [];
		Dictionary<Player, List<Creature>> perPlayerPool = new();

		foreach (MinionBinding slot in vacant)
		{
			Creature host = await CreatureCmd.Add<SirenHelper>(CombatState, null);
			slot.Host = host;
			host.Died += _ => ReleaseBinding(slot);

			foreach (Player p in Creature.CombatState.Players)
			{
				if (!perPlayerPool.TryGetValue(p, out List<Creature>? pool))
				{
					pool = p.PlayerCombatState.Pets
						.Where(pet => pet is { IsAlive: true, Monster: not null } && CanStealMonster(pet.Monster.Id))
						.OrderBy(_ => Rng.NextFloat())
						.ToList();
					perPlayerPool[p] = pool;
				}

				if (pool.Count > 0)
				{
					slot.BoundCompanions[p] = pool[0];
					pool.RemoveAt(0);
				}
			}

			populated.Add(slot);
		}

		ApplyVisualHijacks(populated);
	}

	private bool CanStealMonster(ModelId id) =>
		_stealableMap.Values.Any(m => m.Id.Equals(id));

	private static void ApplyVisualHijacks(List<MinionBinding> populated)
	{
		foreach (MinionBinding slot in populated)
		{
			foreach ((Player owner, Creature companion) in slot.BoundCompanions)
			{
				DetachAndMirrorCompanion(slot, owner, companion);
			}
		}
	}

	private static void DetachAndMirrorCompanion(MinionBinding slot, Player owner, Creature companion)
	{
		if (companion.CombatState != null)
		{
			AccessTools.Method(typeof(PlayerCombatState), "OnPetDied", [typeof(Creature)])
				?.Invoke(owner.PlayerCombatState, [companion]);
			companion.CombatState.RemoveCreature(companion);
			CombatManager.Instance.RemoveCreature(companion);
		}

		NCreature? companionNode = NCombatRoom.Instance.GetCreatureNode(companion);
		if (companionNode != null)
		{
			NCombatRoom.Instance.RemoveCreatureNode(companionNode);
			companionNode.GetParent()?.RemoveChild(companionNode);
			companionNode.QueueFreeSafely();
		}

		if (LocalContext.IsMe(owner) && slot.Host != null)
		{
			SwapEscortAppearance(slot.Host, companion);
		}
	}

	private static void SwapEscortAppearance(Creature escort, Creature sourceCompanion)
	{
		NCreature? hostNode = NCombatRoom.Instance.GetCreatureNode(escort);
		if (hostNode == null || sourceCompanion.Monster == null)
		{
			return;
		}

		try
		{
			NCreatureVisuals? cloned = sourceCompanion.Monster.CreateVisuals();
			if (cloned == null)
			{
				return;
			}

			if (hostNode.Visuals is { } previous && GodotObject.IsInstanceValid(previous))
			{
				hostNode.RemoveChild(previous);
				previous.QueueFree();
			}

			AccessTools.PropertySetter(typeof(NCreature), "Visuals")?.Invoke(hostNode, [cloned]);
			hostNode.AddChild(cloned, forceReadableName: false, Node.InternalMode.Disabled);
			hostNode.MoveChild(cloned, 0);
			cloned.Position = Vector2.Zero;
		}
		catch (Exception ex)
		{
			Log.Error($"[Siren] SwapEscortAppearance failed: {ex}");
		}
	}

	private async Task ReturnCompanionsAsync(MinionBinding slot)
	{
		foreach ((Player owner, Creature companion) in slot.BoundCompanions)
		{
			MonsterModel? model = companion.Monster;
			if (model == null)
			{
				continue;
			}

			AccessTools.Field(typeof(MonsterModel), "_runRng")?.SetValue(model, null);
			AccessTools.Field(typeof(MonsterModel), "_creature")?.SetValue(model, null);
			AccessTools.Field(typeof(MonsterModel), "_moveStateMachine")?.SetValue(model, null);

			Creature restored = CombatState.CreateCreature(model, CombatSide.Player, null);
			await PlayerCmd.AddPet(restored, owner);
		}

		slot.BoundCompanions.Clear();
	}

	private async Task ClearPartySlowAsync()
	{
		foreach (Player p in Creature.CombatState.Players)
		{
			if (p.Creature.GetPower<SlowPower>() is { } slow)
			{
				await PowerCmd.Remove(slow);
			}
		}
	}

	private void TriggerBodyClip(string clipName)
	{
		if (BodyPlayer is { } player && player.HasAnimation(clipName))
		{
			player.Play(clipName);
		}
	}
}
