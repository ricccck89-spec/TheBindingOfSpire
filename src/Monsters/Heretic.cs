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
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Monsters;

/// <summary>
/// Act 2 Boss: The Heretic (大异端) — Repentance wiki-faithful two-phase boss &amp; full authentic VFX/SFX:
/// - Phase 1: Official 256×128 Heretic Pentagram + translucent Idle + Summoning ritual beams to 3 Purple Cultists
/// - 7 parabolic purple fireballs onto pulsing ground target markers, each bursting into 6 radial fire_jet_purple pillars
/// - Divebomb with target reticle + growing shadow -> 8 radial multi-step lines of fire_jet_purple + dislocated jaw reset Sound
/// - Chained Brimstone: summons 5-6 grounded purple fireplaces on-demand in zigzag arena formation -> charges &amp; fires official tiled purple Brimstone laser chaining through every fireplace into the player -> dissolves fireplaces
/// - Shadow Charge: ExitLeft + lane telegraphs + 4 alternating passes with smoke afterimages &amp; ChargeEnd chomp bite bursts
/// - Death: glowing fiery purple eye drops to the floor and erupts 4 cardinal lines of fire_jet_purple pillars!
/// </summary>
public class Heretic : MonsterModel
{
	private sealed class ArenaFireplace
	{
		public Node2D Root { get; init; } = null!;
		public Sprite2D WoodSprite { get; init; } = null!;
		public Sprite2D FlameSprite { get; init; } = null!;
		public Vector2 GlobalPos { get; init; }
		public int AnimSeed { get; init; }
		public bool IsLit { get; set; }
	}

	private const int BaseHp = 420;
	private const int HighAscHp = 460;
	private const int InitialCultistCount = 3;

	private const int FireballHitBaseDmg = 3;
	private const int FireballHitHighDmg = 4;
	private const int FireballCount = 7;

	private const int DiveBaseDmg = 18;
	private const int DiveHighDmg = 22;

	private const int ChainBeamHitBaseDmg = 5;
	private const int ChainBeamHitHighDmg = 6;

	private const int ChargeHitBaseDmg = 5;
	private const int ChargeHitHighDmg = 6;
	private const int ChargeRepeats = 4;

	private static readonly Vector2[] CultistOffsets =
	[
		new(-245f, -35f),
		new(225f, -15f),
		new(-120f, -195f)
	];

	private readonly List<ArenaFireplace> _arenaFireplaces = [];
	private readonly List<ArenaFireplace> _litFireOrder = [];
	private Sprite2D? _pentagramNode;
	private Action? _flameAnimTick;
	private SceneTree? _boundTree;

	private Vector2 _homePosition;
	private bool _hasHomePosition;
	private bool _isPhase2;

	private int FireballDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, FireballHitHighDmg, FireballHitBaseDmg);
	private int DiveDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, DiveHighDmg, DiveBaseDmg);
	private int ChainBeamDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ChainBeamHitHighDmg, ChainBeamHitBaseDmg);
	private int ChargeDmg => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, ChargeHitHighDmg, ChargeHitBaseDmg);
	private int DesiredFireCount => Creature.CurrentHp * 2 >= Creature.MaxHp ? 5 : 6;

	public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, HighAscHp, BaseHp);
	public override int MaxInitialHp => MinInitialHp;
	public override float DeathAnimLengthOverride => 1.5f;
	public override bool ShouldFadeAfterDeath => false;
	public override bool ShouldDisappearFromDoom => false;
	protected override string VisualsPath => "res://BindingOfTheSpire/monsters/heretic_procedural";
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
		List<Vector2> list = [];
		foreach (Creature t in targets.Where(t => t.IsAlive))
		{
			list.Add(GetCreatureCenter(t, new Vector2(480f, 520f)));
		}
		if (list.Count == 0)
		{
			Creature? fallback = CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
			if (fallback != null)
			{
				list.Add(GetCreatureCenter(fallback, new Vector2(480f, 520f)));
			}
		}
		return list;
	}

	private List<Vector2> GetTargetFloors(IReadOnlyList<Creature> targets)
	{
		List<Vector2> list = [];
		foreach (Creature t in targets.Where(t => t.IsAlive))
		{
			list.Add(GetCreatureFloor(t, new Vector2(480f, 640f)));
		}
		if (list.Count == 0)
		{
			Creature? fallback = CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
			if (fallback != null)
			{
				list.Add(GetCreatureFloor(fallback, new Vector2(480f, 640f)));
			}
		}
		return list;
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

	private void SetBossOpacity(float alpha, bool ghostlyTint = false)
	{
		NCreature? node = ResolveNode();
		if (node?.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			node.Visuals.Modulate = ghostlyTint
				? new Color(0.86f, 0.72f, 1.0f, alpha)
				: new Color(1f, 1f, 1f, alpha);
		}
	}

	private int LivingCultistCount() =>
		CombatState.Enemies.Count(e => e.IsAlive && e.Monster is HereticCultist);

	private NCreature? ResolveFirstPlayerNode(IReadOnlyList<Creature> targets)
	{
		Creature? victim = targets.FirstOrDefault(t => t.IsAlive)
			?? CombatState.Players.Select(p => p.Creature).FirstOrDefault(c => c.IsAlive);
		NCreature? victimNode = victim != null ? NCombatRoom.Instance?.GetCreatureNode(victim) : null;
		return victimNode != null && GodotObject.IsInstanceValid(victimNode) ? victimNode : null;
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
			Tween trailTw = NCombatRoom.Instance.CreateTween();
			trailTw.TweenMethod(Callable.From<float>(u =>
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

	private void PlaceCultistAtSlot(Creature cultist, int slotIndex)
	{
		CaptureHomePosition();
		NCreature? bossNode = ResolveNode();
		NCreature? cNode = NCombatRoom.Instance?.GetCreatureNode(cultist);
		if (bossNode == null || cNode == null || !GodotObject.IsInstanceValid(cNode))
		{
			return;
		}

		Vector2 anchor = _hasHomePosition ? _homePosition : bossNode.Position;
		Vector2 offset = CultistOffsets[Math.Min(slotIndex, CultistOffsets.Length - 1)];
		Vector2 slotPos = anchor + offset;
		cNode.Position = slotPos;
		if (cultist.Monster is HereticCultist cultistModel)
		{
			cultistModel.SetHomePosition(slotPos);
		}
	}

	private void EnsureFlameAnimLoop()
	{
		if (_flameAnimTick != null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		SceneTree? tree = NCombatRoom.Instance?.GetTree();
		if (tree == null)
		{
			return;
		}

		_boundTree = tree;
		_flameAnimTick = () =>
		{
			ulong nowMs = Time.GetTicksMsec();
			int baseFlameFrame = (int)(nowMs / 66UL); // exact 15 FPS
			int baseWoodFrame = (int)(nowMs / 100UL);
			for (int i = _arenaFireplaces.Count - 1; i >= 0; i--)
			{
				ArenaFireplace fp = _arenaFireplaces[i];
				if (!GodotObject.IsInstanceValid(fp.Root))
				{
					_arenaFireplaces.RemoveAt(i);
					continue;
				}
				if (fp.IsLit)
				{
					int ff = (baseFlameFrame + fp.AnimSeed) % HereticVfxHelper.PurpleFireFrames.Length;
					int wf = (baseWoodFrame + fp.AnimSeed) % HereticVfxHelper.FireplaceLitFrames.Length;
					fp.FlameSprite.Visible = true;
					fp.FlameSprite.RegionRect = HereticVfxHelper.PurpleFireFrames[ff];
					fp.WoodSprite.RegionRect = HereticVfxHelper.FireplaceLitFrames[wf];
				}
				else
				{
					fp.FlameSprite.Visible = false;
					fp.WoodSprite.RegionRect = HereticVfxHelper.FireplaceUnlitRegion;
				}
			}
		};
		_boundTree.ProcessFrame += _flameAnimTick;
	}

	private void DetachFlameAnimLoop()
	{
		if (_boundTree != null && _flameAnimTick != null)
		{
			try
			{
				_boundTree.ProcessFrame -= _flameAnimTick;
			}
			catch
			{
			}
		}
		_flameAnimTick = null;
		_boundTree = null;
	}

	private void ClearSummonedFireplaces()
	{
		DetachFlameAnimLoop();
		foreach (ArenaFireplace fp in _arenaFireplaces)
		{
			if (GodotObject.IsInstanceValid(fp.Root))
			{
				fp.Root.QueueFree();
			}
		}
		_arenaFireplaces.Clear();
		_litFireOrder.Clear();
	}

	private void ClearArenaVisuals()
	{
		ClearSummonedFireplaces();
		if (_pentagramNode != null && GodotObject.IsInstanceValid(_pentagramNode))
		{
			_pentagramNode.QueueFree();
		}
		_pentagramNode = null;
	}

	/// <summary>
	/// Summons 5 (or 6 at &lt;50% HP) lit purple fireplaces strictly during the Brimstone attack,
	/// grounded cleanly on the battlefield floor plane in a staggered zigzag between Heretic and the player.
	/// </summary>
	private async Task SummonFireplacesForBrimstoneAsync(int count, IReadOnlyList<Creature> targets)
	{
		ClearSummonedFireplaces();
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		NCombatRoom? room = NCombatRoom.Instance;
		Control? vfxRoot = room?.CombatVfxContainer;
		NCreature? bossNode = ResolveNode();
		if (room == null || vfxRoot == null || bossNode == null)
		{
			return;
		}

		Texture2D? baseTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIREPLACE_PURPLE);
		Texture2D? flameTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
		if (baseTex == null || flameTex == null)
		{
			return;
		}

		Vector2 bossFloor = bossNode.GlobalPosition;
		NCreature? playerNode = ResolveFirstPlayerNode(targets);
		Vector2 playerFloor = playerNode != null ? playerNode.GlobalPosition : bossFloor + new Vector2(-780f, 0f);
		float floorY = (bossFloor.Y + playerFloor.Y) * 0.5f;

		// Grounded zigzag along the combat floor plane between Heretic (right) and Player (left)
		float startX = Mathf.Lerp(bossFloor.X, playerFloor.X, 0.16f);
		float endX = Mathf.Lerp(bossFloor.X, playerFloor.X, 0.80f);

		IsaacBossAnm2Actor? actor = ResolveActor();
		Vector2 bossCenter = GetCreatureCenter(Creature, bossFloor + new Vector2(0f, -160f));

		for (int i = 0; i < count; i++)
		{
			float t = count <= 1 ? 0.5f : (float)i / (count - 1);
			float x = Mathf.Lerp(startX, endX, t);
			// Alternate gently between back-row floor (-92px) and front-row floor (+22px) — never floating in the sky
			float yOffset = (i % 2 == 0) ? -92f : 22f;
			Vector2 pos = new(x, floorY + yOffset);

			Vector2 delta = pos - bossCenter;
			string pointAnim = delta.X < -160f ? "PointLeft" : (delta.X > 80f ? "PointRight" : "PointDown");
			actor?.PlayAnim(pointAnim);

			await HereticVfxHelper.PlayFireplaceIgniteWispAsync(bossCenter, pos, i);

			Node2D brazier = new() { ZIndex = yOffset < 0f ? 42 : 52 };
			vfxRoot.AddChild(brazier);
			brazier.GlobalPosition = pos;

			Sprite2D wood = new()
			{
				Texture = baseTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = HereticVfxHelper.FireplaceLitFrames[0],
				Scale = new Vector2(2.5f, 2.5f),
				Position = new Vector2(0f, 6f)
			};
			brazier.AddChild(wood);

			Sprite2D flame = new()
			{
				Texture = flameTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = HereticVfxHelper.PurpleFireFrames[i % HereticVfxHelper.PurpleFireFrames.Length],
				Scale = new Vector2(2.05f, 2.05f),
				Position = new Vector2(0f, -20f),
				Visible = true
			};
			brazier.AddChild(flame);

			ArenaFireplace fp = new()
			{
				Root = brazier,
				WoodSprite = wood,
				FlameSprite = flame,
				GlobalPos = pos,
				AnimSeed = i,
				IsLit = true
			};
			_arenaFireplaces.Add(fp);
			_litFireOrder.Add(fp);
			EnsureFlameAnimLoop();
		}
	}

	protected override MonsterMoveStateMachine GenerateMoveStateMachine()
	{
		MoveState summon = new("SUMMON_RITUAL_MOVE", ExecuteSummonRitualAsync, new SummonIntent(), new BuffIntent());
		MoveState phase1Wait = new("PHASE1_INTANGIBLE_MOVE", ExecutePhase1WaitAsync, new BuffIntent());

		MoveState materialize = new("MATERIALIZE_MOVE", ExecuteMaterializeAsync, new BuffIntent());
		MoveState fireballs = new("FIREBALL_VOLLEY_MOVE", ExecuteFireballVolleyAsync, new MultiAttackIntent(FireballDmg, FireballCount));
		MoveState dive = new("DIVEBOMB_MOVE", ExecuteDivebombAsync, new SingleAttackIntent(DiveDmg));
		MoveState chainBeam = new("BRIMSTONE_CHAIN_MOVE", ExecuteChainBeamAsync, new MultiAttackIntent(ChainBeamDmg, () => DesiredFireCount), new DebuffIntent(strong: true));
		MoveState shadowCharge = new("SHADOW_CHARGE_MOVE", ExecuteShadowChargeAsync, new MultiAttackIntent(ChargeDmg, ChargeRepeats));

		ConditionalBranchState phase1Check = new("HERETIC_PHASE1_CHECK");
		phase1Check.AddState(materialize, () => LivingCultistCount() == 0);
		phase1Check.AddState(phase1Wait, () => true);

		summon.FollowUpState = phase1Check;
		phase1Wait.FollowUpState = phase1Check;

		materialize.FollowUpState = fireballs;
		fireballs.FollowUpState = dive;
		dive.FollowUpState = chainBeam;
		chainBeam.FollowUpState = shadowCharge;
		shadowCharge.FollowUpState = fireballs;

		return new MonsterMoveStateMachine(
			[summon, phase1Wait, materialize, fireballs, dive, chainBeam, shadowCharge, phase1Check],
			summon);
	}

	public override async Task AfterAddedToRoom()
	{
		_isPhase2 = false;
		_hasHomePosition = false;
		CaptureHomePosition();
		Creature.Died += OnHereticDied;
		await PowerCmd.Apply<HereticIntangiblePower>(Choice, Creature, 1m, Creature, null);
		await PowerCmd.Apply<HereticRitualPower>(Choice, Creature, 1m, Creature, null);

		// Keep full Idle silhouette with ghostly purple translucency instead of IdleInvis (which hides body layers).
		SetBossOpacity(0.45f, ghostlyTint: true);
		ResolveActor()?.PlayAnim("Idle");

		// Official Repentance 256×128 Heretic Pentagram (no unlit fireplaces sitting on the floor!)
		_pentagramNode = HereticVfxHelper.SpawnHereticPentagram(GetCreatureFloor(Creature, new Vector2(1280f, 640f)));
	}

	public override void BeforeRemovedFromRoom()
	{
		ClearArenaVisuals();
		if (Creature != null)
		{
			Creature.Died -= OnHereticDied;
		}
	}

	private void OnHereticDied(Creature _)
	{
		Vector2 bossCenter = GetCreatureCenter(Creature, new Vector2(1280f, 480f));
		Vector2 bossFloor = GetCreatureFloor(Creature, new Vector2(1280f, 640f));
		ClearArenaVisuals();
		SetBossOpacity(1f);
		ResolveActor()?.PlayAnim("Death");
		TaskHelper.RunSafely(HereticVfxHelper.PlayDeathEyeAndCardinalFiresAsync(bossCenter, bossFloor));
		Creature.Died -= OnHereticDied;
	}

	private async Task ExecuteSummonRitualAsync(IReadOnlyList<Creature> _)
	{
		CaptureHomePosition();
		SetBossOpacity(0.45f, ghostlyTint: true);
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Summoning");
			EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_HERETIC_CHARGE, 0.58f);
			await actor.WaitUntilSpecificEventTriggered("Sound", 0.9f);
		}

		int existing = LivingCultistCount();
		int needed = InitialCultistCount - existing;
		List<Vector2> cultistFloors = [];
		for (int i = 0; i < needed; i++)
		{
			Creature cultist = await CreatureCmd.Add<HereticCultist>(CombatState, null);
			// Immediately place each newly created cultist at its exact flank coordinate — never stack at origin.
			PlaceCultistAtSlot(cultist, existing + i);
			cultistFloors.Add(GetCreatureFloor(cultist, new Vector2(1100f, 600f)));
		}

		HereticVfxHelper.PlaySummonRitualVfx(GetCreatureCenter(Creature, new Vector2(1280f, 480f)), cultistFloors, _pentagramNode);

		if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("End", 1.5f);
			actor.PlayAnim("Idle");
		}
		SetBossOpacity(0.45f, ghostlyTint: true);
	}

	private async Task ExecutePhase1WaitAsync(IReadOnlyList<Creature> targets)
	{
		if (LivingCultistCount() == 0)
		{
			await ExecuteMaterializeAsync(targets);
			return;
		}

		SetBossOpacity(0.45f, ghostlyTint: true);
		ResolveActor()?.PlayAnim("Idle");
		await PowerCmd.Apply<HereticRitualPower>(Choice, Creature, 1m, Creature, null);
	}

	private async Task ExecuteMaterializeAsync(IReadOnlyList<Creature> _)
	{
		if (_isPhase2)
		{
			return;
		}

		_isPhase2 = true;
		if (Creature.GetPower<HereticIntangiblePower>() is { } veil)
		{
			await PowerCmd.Remove(veil);
		}

		HereticVfxHelper.PlayMaterializeTransitionVfx(GetCreatureFloor(Creature, new Vector2(1280f, 640f)), _pentagramNode);
		_pentagramNode = null;

		SetBossOpacity(1f);
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("InvisEnd");
			EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.SFX_HERETIC_CHARGE, 0.65f);
			await actor.WaitUntilSpecificEventTriggered("End", 1.2f);
			actor.PlayAnim("Idle");
		}
	}

	private async Task ExecuteFireballVolleyAsync(IReadOnlyList<Creature> targets)
	{
		SetBossOpacity(1f);
		IsaacBossAnm2Actor? actor = ResolveActor();
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack2");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.7f);
		}

		Vector2 bossCenter = GetCreatureCenter(Creature, new Vector2(1280f, 480f));
		Task volleyTask = HereticVfxHelper.PlayFireballVolleyVfxAsync(bossCenter, GetTargetFloors(targets));
		await Cmd.Wait(0.32f);
		await DamageCmd.Attack(FireballDmg).WithHitCount(FireballCount).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await volleyTask;
		actor?.PlayAnim("Idle");
	}

	private async Task ExecuteDivebombAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		SetBossOpacity(1f);
		IsaacBossAnm2Actor? actor = ResolveActor();
		NCreature? bossNode = ResolveNode();
		NCreature? victimNode = ResolveFirstPlayerNode(targets);
		Vector2 landingFloor = victimNode != null ? victimNode.GlobalPosition + new Vector2(175f, 0f) : new Vector2(680f, 640f);

		var telegraph = HereticVfxHelper.PlayDivebombTelegraph(landingFloor);
		if (bossNode != null && victimNode != null && _hasHomePosition)
		{
			actor?.ResetCompletionSource();
			actor?.PlayAnim("Divebomb");
			Vector2 skyPos = _homePosition + new Vector2(-120f, -260f);
			Vector2 impactPos = new Vector2(victimNode.Position.X + 185f, victimNode.Position.Y);
			await TweenPositionAsync(bossNode, skyPos, 0.34f, Tween.TransitionType.Quad, Tween.EaseType.Out);
			await TweenPositionAsync(bossNode, impactPos, 0.22f, Tween.TransitionType.Cubic, Tween.EaseType.In);
		}
		else if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Divebomb");
			await actor.WaitUntilSpecificEventTriggered("Shoot", 1.1f);
		}

		HereticVfxHelper.ClearDivebombTelegraph(telegraph);
		HereticVfxHelper.PlayDivebombImpactVfx(bossNode?.GlobalPosition ?? landingFloor);
		await DamageCmd.Attack(DiveDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<VulnerablePower>(Choice, Creature, 1m, Creature, null);

		// Wait for Heretic's dislocated jaw snap-back Sound trigger (frame 79)
		if (actor != null)
		{
			await actor.WaitUntilSpecificEventTriggered("Sound", 0.9f);
			HereticVfxHelper.PlayJawResetSfx();
			await Cmd.Wait(0.22f);
		}

		if (bossNode != null && _hasHomePosition)
		{
			await TweenPositionAsync(bossNode, _homePosition, 0.38f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
		}
		actor?.PlayAnim("Idle");
	}

	private async Task ExecuteChainBeamAsync(IReadOnlyList<Creature> targets)
	{
		SetBossOpacity(1f);
		int count = DesiredFireCount;

		// Only summon purple fireplaces right when firing the chained purple Brimstone!
		await SummonFireplacesForBrimstoneAsync(count, targets);

		IsaacBossAnm2Actor? actor = ResolveActor();
		Vector2 bossEyePos = GetCreatureCenter(Creature, new Vector2(1260f, 460f)) + new Vector2(-28f, -38f);
		if (actor != null)
		{
			actor.ResetCompletionSource();
			actor.PlayAnim("Attack1");
			HereticVfxHelper.PlayBrimstoneChargeSwirl(bossEyePos);
			await actor.WaitUntilSpecificEventTriggered("Shoot", 0.95f);
		}
		else
		{
			HereticVfxHelper.PlayBrimstoneChargeSwirl(bossEyePos);
		}

		List<Vector2> litPositions = _litFireOrder.Select(fp => fp.GlobalPos).ToList();
		int hits = Math.Max(count, litPositions.Count);
		Task beamTask = HereticVfxHelper.PlayChainedPurpleBrimstoneAsync(bossEyePos, litPositions, GetTargetCenters(targets));

		await Cmd.Wait(0.24f);
		await DamageCmd.Attack(ChainBeamDmg).WithHitCount(hits).FromMonster(this).WithNoAttackerAnim().Execute(null);
		await PowerCmd.Apply<VulnerablePower>(Choice, targets, 1m, Creature, null);
		await beamTask;

		ClearSummonedFireplaces();
		actor?.PlayAnim("Idle");
	}

	private async Task ExecuteShadowChargeAsync(IReadOnlyList<Creature> targets)
	{
		CaptureHomePosition();
		IsaacBossAnm2Actor? actor = ResolveActor();
		NCreature? bossNode = ResolveNode();
		NCreature? victimNode = ResolveFirstPlayerNode(targets);

		if (bossNode != null && victimNode != null && _hasHomePosition)
		{
			// Fade & exit left with dark smoke
			actor?.PlayAnim("ExitLeft");
			HereticVfxHelper.SpawnSmokePuff(bossNode.GlobalPosition + new Vector2(0f, -120f), 2.5f);
			SetBossOpacity(0.55f, ghostlyTint: true);
			await TweenPositionAsync(bossNode, bossNode.Position + new Vector2(-180f, 0f), 0.24f, Tween.TransitionType.Quad, Tween.EaseType.In);

			Vector2 leftSide = new(victimNode.Position.X - 270f, victimNode.Position.Y);
			Vector2 rightSide = new(victimNode.Position.X + 270f, victimNode.Position.Y);
			Vector2 targetCenter = GetCreatureCenter(targets.FirstOrDefault(t => t.IsAlive), victimNode.VfxSpawnPosition);

			for (int i = 0; i < ChargeRepeats; i++)
			{
				bool fromRight = i % 2 == 0;
				Vector2 startLocal = fromRight ? rightSide : leftSide;
				Vector2 endLocal = fromRight ? leftSide : rightSide;

				bossNode.Position = startLocal;
				Vector2 edgeGlobal = bossNode.GlobalPosition + new Vector2(0f, -110f);
				HereticVfxHelper.PlayShadowChargeTelegraph(edgeGlobal, targetCenter);
				await Cmd.Wait(0.10f);

				actor?.PlayAnim(fromRight ? "ChargeLeft" : "ChargeRight");
				await TweenPositionAsync(bossNode, endLocal, 0.20f, Tween.TransitionType.Linear, Tween.EaseType.InOut,
					() => HereticVfxHelper.SpawnChargeAfterimage(bossNode.GlobalPosition + new Vector2(0f, -110f)));

				actor?.PlayAnim(fromRight ? "ChargeEndLeft" : "ChargeEndRight");
				HereticVfxHelper.PlayShadowBiteVfx(targetCenter);
				await DamageCmd.Attack(ChargeDmg).FromMonster(this).WithNoAttackerAnim().Execute(null);
			}

			actor?.PlayAnim("ChargeFinishRight");
			HereticVfxHelper.SpawnSmokePuff(bossNode.GlobalPosition + new Vector2(0f, -110f), 2.2f);
			SetBossOpacity(1f);
			await TweenPositionAsync(bossNode, _homePosition, 0.30f, Tween.TransitionType.Sine, Tween.EaseType.InOut);
		}
		else
		{
			await DamageCmd.Attack(ChargeDmg).WithHitCount(ChargeRepeats).FromMonster(this).WithNoAttackerAnim().Execute(null);
		}

		actor?.PlayAnim("Idle");
	}
}
