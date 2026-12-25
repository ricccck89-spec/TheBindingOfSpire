using System;
using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Faithful Repentance bomb visual composer based directly on official bombcostumes.xml,
/// entities2.xml (Entity 4 variants), and all 30 extracted official spritesheets under
/// gfx/items/pick ups/bombs/costumes/.
///
/// Rendering layer order (back to front):
///   0. back    : hot_flames / wide_hot_flames (5-frame animation)
///   1. body    : base or synergy-combined bomb body (21 spritesheets + rocket)
///   2. body2   : homing purple reticle aura (4-frame animation)
///   3. front   : sad_tears / sad_tears_blood (6-frame animation)
///   4. spark   : bomb_spark fuse animation (8-frame, omitted for poison; rocket uses exhaust)
///   5. overlay : glitter_sparkle 4-phase twinkling star animation
///
/// Size tiers (matching official 0/1/2/3 .anm2 sets):
///   0 = Small  (32x32) : Scatter mini-bombs
///   1 = Normal (32x32) : Standard placed/thrown bombs (e.g. 4.5.0 Poison Bomb)
///   2 = Large  (48x48) : Mr. Mega or Mr. Boom (e.g. 4.6.0 Big Poison Bomb)
///   3 = Huge   (48x48) : Mr. Mega + Bomber Boy / Mr. Mega + Mr. Boom
/// </summary>
public static class BombVisualHelper
{
	private static Texture2D? _classicGrayIcon;

	public enum BombVariant
	{
		Auto = -1,
		Normal = 0,
		Butt = 9,
		Rocket = 19
	}

	public struct BombModifiers
	{
		public bool Hot;
		public bool Fast;
		public bool Glitter;
		public bool MrMega;
		public bool Bobby;
		public bool BobsCurse;
		public bool Butt;
		public bool Sad;
		public bool BomberBoy;
		public bool Scatter;
		public bool Sticky;
		public bool Rocket;
		public bool Blood;
		public bool Brimstone;
		public bool Ghost;
		public bool Nancy;
		public bool Pyromaniac;
		public bool HostHat;
		public bool Bogo;
		public bool Pyro;

		public readonly int VisualMask =>
			(Hot ? 1 : 0) |
			(Fast ? 2 : 0) |
			(Glitter ? 4 : 0) |
			(MrMega ? 8 : 0) |
			(Bobby ? 16 : 0) |
			(BobsCurse ? 32 : 0) |
			(Butt ? 64 : 0) |
			(Sad ? 128 : 0) |
			(BomberBoy ? 256 : 0) |
			(Scatter ? 512 : 0) |
			(Sticky ? 1024 : 0) |
			(Rocket ? 2048 : 0) |
			(Blood ? 4096 : 0) |
			(Brimstone ? 8192 : 0) |
			(Ghost ? 16384 : 0) |
			(Nancy ? 32768 : 0);
	}

	public readonly struct ResolvedBombAppearance
	{
		public BombVariant Variant { get; init; }
		public int SizeTier { get; init; }
		public string? BackLayer { get; init; }
		public string BodyLayer { get; init; }
		public string? Body2Layer { get; init; }
		public string? FrontLayer { get; init; }
		public bool HasSpark { get; init; }
		public bool HasExhaust { get; init; }
		public string? OverlayLayer { get; init; }

		public override string ToString() =>
			$"var={Variant}, sz={SizeTier}, back={BackLayer ?? "-"}, body={BodyLayer}, body2={Body2Layer ?? "-"}, front={FrontLayer ?? "-"}, spark={HasSpark}, exhaust={HasExhaust}, overlay={OverlayLayer ?? "-"}";
	}

	private readonly struct SparkPivot
	{
		public readonly int X;
		public readonly int Y;
		public SparkPivot(int x, int y) { X = x; Y = y; }
	}

	// Exact spark pivots (XPivot, YPivot) extracted from official Repentance <bodyName><0..3>.anm2 Pulse Layer 1
	private static readonly Dictionary<string, SparkPivot[]> SparkPivots = new Dictionary<string, SparkPivot[]>(StringComparer.Ordinal)
	{
		["bomb"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["hot"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(25, 34), new SparkPivot(28, 37) },
		["sad"] = new[] { new SparkPivot(26, 29), new SparkPivot(27, 30), new SparkPivot(29, 36), new SparkPivot(34, 40) },
		["poop"] = new[] { new SparkPivot(22, 28), new SparkPivot(24, 28), new SparkPivot(24, 35), new SparkPivot(27, 36) },
		["glitter"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["bomber"] = new[] { new SparkPivot(21, 28), new SparkPivot(21, 29), new SparkPivot(23, 35), new SparkPivot(24, 41) },
		["sticky"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["scatter"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["sticky_hot"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(25, 34), new SparkPivot(28, 37) },
		["scatter_poison"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["sticky_sad"] = new[] { new SparkPivot(26, 29), new SparkPivot(27, 30), new SparkPivot(29, 36), new SparkPivot(34, 40) },
		["glitter_sad"] = new[] { new SparkPivot(26, 29), new SparkPivot(27, 30), new SparkPivot(29, 36), new SparkPivot(34, 40) },
		["poop_sad"] = new[] { new SparkPivot(22, 28), new SparkPivot(24, 28), new SparkPivot(24, 35), new SparkPivot(27, 36) },
		["glitter_hot"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(25, 34), new SparkPivot(28, 37) },
		["ghost"] = new[] { new SparkPivot(26, 29), new SparkPivot(27, 30), new SparkPivot(29, 36), new SparkPivot(34, 40) },
		["glitter_ghost"] = new[] { new SparkPivot(26, 29), new SparkPivot(27, 30), new SparkPivot(29, 36), new SparkPivot(34, 40) },
		["poop_ghost"] = new[] { new SparkPivot(22, 28), new SparkPivot(24, 28), new SparkPivot(24, 35), new SparkPivot(27, 36) },
		["blood"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 33), new SparkPivot(28, 36) },
		["scatter_blood"] = new[] { new SparkPivot(23, 26), new SparkPivot(24, 27), new SparkPivot(27, 34), new SparkPivot(28, 37) },
		["brimstone"] = new[] { new SparkPivot(20, 31), new SparkPivot(19, 32), new SparkPivot(22, 41), new SparkPivot(22, 42) }
	};

	public static BombModifiers GetAllModifiers(Player? player)
	{
		BombModifiers m = default;
		if (player == null)
		{
			return m;
		}
		foreach (var r in player.Relics)
		{
			switch (r)
			{
				case HotBombs: m.Hot = true; break;
				case FastBombs: m.Fast = true; break;
				case GlitterBombs: m.Glitter = true; break;
				case MrMega: m.MrMega = true; break;
				case BobbyBomb: m.Bobby = true; break;
				case BobsCurse: m.BobsCurse = true; break;
				case ButtBombs: m.Butt = true; break;
				case SadBombs: m.Sad = true; break;
				case BomberBoy: m.BomberBoy = true; break;
				case ScatterBombs: m.Scatter = true; break;
				case StickyBombs: m.Sticky = true; break;
				case RocketInAJar: m.Rocket = true; break;
				case BloodBombs: m.Blood = true; break;
				case BrimstoneBombs: m.Brimstone = true; break;
				case GhostBombs: m.Ghost = true; break;
				case NancyBombs: m.Nancy = true; break;
				case Pyromaniac: m.Pyromaniac = true; break;
				case HostHat: m.HostHat = true; break;
				case BogoBombs: m.Bogo = true; break;
				case Pyro: m.Pyro = true; break;
			}
		}
		return m;
	}

	public static (bool hasHot, bool hasFast, bool hasGlitter) GetModifiers(Player? player)
	{
		BombModifiers m = GetAllModifiers(player);
		return (m.Hot, m.Fast, m.Glitter);
	}

	/// <summary>
	/// Always returns the classic gray skull bomb icon for the top-bar HUD and bomb rewards.
	/// </summary>
	public static Texture2D? GetClassicBombIcon()
	{
		if (_classicGrayIcon != null && GodotObject.IsInstanceValid(_classicGrayIcon))
		{
			return _classicGrayIcon;
		}
		Texture2D? sheetTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOMB);
		if (sheetTex == null)
		{
			return null;
		}
		_classicGrayIcon = new AtlasTexture
		{
			Atlas = sheetTex,
			Region = new Rect2(0f, 0f, 32f, 32f)
		};
		return _classicGrayIcon;
	}

	/// <summary>
	/// Backwards-compatible wrapper that always returns the classic gray bomb icon for UI elements.
	/// </summary>
	public static Texture2D? GetBombTexture(Player? player) => GetClassicBombIcon();

	public static Texture2D? GetBombTexture(bool hasHot, bool hasFast, bool hasGlitter) => GetClassicBombIcon();

	/// <summary>
	/// Resolves the exact Repentance multi-layer bomb costume according to official bombcostumes.xml.
	/// Rules are evaluated strictly top-to-bottom; later rules override only the layers they specify,
	/// while orthogonal layers (back, body2, front, overlay) stack together.
	/// </summary>
	public static ResolvedBombAppearance ResolveAppearance(
		BombModifiers mods,
		BombVariant variantOverride = BombVariant.Auto,
		int? sizeOverride = null)
	{
		BombVariant variant = variantOverride != BombVariant.Auto
			? variantOverride
			: (mods.Rocket ? BombVariant.Rocket : BombVariant.Normal);

		int sizeTier;
		if (sizeOverride.HasValue)
		{
			sizeTier = Math.Clamp(sizeOverride.Value, 0, 3);
		}
		else if (mods.MrMega)
		{
			sizeTier = mods.BomberBoy ? 3 : 2;
		}
		else
		{
			sizeTier = 1;
		}

		// Variant 19: Rocket in a Jar
		if (variant == BombVariant.Rocket)
		{
			return new ResolvedBombAppearance
			{
				Variant = BombVariant.Rocket,
				SizeTier = sizeTier,
				BackLayer = null,
				BodyLayer = "rocket",
				Body2Layer = null,
				FrontLayer = null,
				HasSpark = false,
				HasExhaust = true,
				OverlayLayer = mods.Glitter ? "glitter_sparkle" : null
			};
		}

		// Variant 9: Butt Bomb (for No. 2) — exact rules from bombcostumes.xml <bomb variant="9">
		if (variant == BombVariant.Butt)
		{
			string body = "poop";
			string? back = null;
			string? body2 = null;
			string? front = null;
			string? overlay = null;

			if (mods.Bobby) body2 = "homing";
			if (mods.Hot) back = "hot_flames";
			if (mods.Glitter) overlay = "glitter_sparkle";
			if (mods.Sad)
			{
				body = "poop_sad";
				front = "sad_tears";
			}
			if (mods.Ghost) body = "poop_ghost";
			if (mods.Sad && mods.Blood) front = "sad_tears_blood";

			return new ResolvedBombAppearance
			{
				Variant = BombVariant.Butt,
				SizeTier = sizeTier,
				BackLayer = back,
				BodyLayer = body,
				Body2Layer = body2,
				FrontLayer = front,
				HasSpark = true,
				HasExhaust = false,
				OverlayLayer = overlay
			};
		}

		// Variant 0: Standard Bomb — exact top-to-bottom rule evaluation from Repentance bombcostumes.xml
		string vBody = "bomb";
		string? vBack = null;
		string? vBody2 = null;
		string? vFront = null;
		string? vOverlay = null;

		if (mods.Bobby) vBody2 = "homing";
		if (mods.Hot) { vBody = "hot"; vBack = "hot_flames"; }
		if (mods.Sad) vBody = "sad";
		if (mods.BobsCurse) vBody = "poison";
		if (mods.Butt) vBody = "poop";
		if (mods.Glitter) { vBody = "glitter"; vOverlay = "glitter_sparkle"; }
		if (mods.Glitter && mods.Hot) vBody = "glitter_hot"; // Official costumes/glitter_hot.png synergy
		if (mods.BomberBoy) vBody = "bomber";
		if (mods.Sticky) vBody = "sticky";
		if (mods.Scatter) vBody = "scatter";

		// Synergy composite bodies (AB+)
		if (mods.Sticky && mods.Hot) vBody = "sticky_hot";
		if (mods.Scatter && mods.BobsCurse) vBody = "scatter_poison";

		if (mods.Sad && !mods.BomberBoy && !mods.Scatter) vFront = "sad_tears";
		if (mods.Sad && mods.Sticky) { vBody = "sticky_sad"; vFront = "sad_tears"; }
		if (mods.Sad && mods.Glitter) { vBody = "glitter_sad"; vFront = "sad_tears"; }
		if (mods.Sad && mods.Butt) { vBody = "poop_sad"; vFront = "sad_tears"; }

		// Repentance rules
		if (mods.Ghost) vBody = "ghost";
		if (mods.Glitter && mods.Ghost) vBody = "glitter_ghost";
		if (mods.Butt && mods.Ghost) vBody = "poop_ghost";

		if (mods.Sad && mods.Blood && !mods.BomberBoy && !mods.Scatter) vFront = "sad_tears_blood";
		if (mods.Blood && !mods.Sad) vBody = "blood";
		if (mods.Scatter && mods.Blood) vBody = "scatter_blood";
		if (mods.Brimstone) vBody = "brimstone";
		if (mods.Brimstone && mods.Hot) vBack = "wide_hot_flames";

		return new ResolvedBombAppearance
		{
			Variant = BombVariant.Normal,
			SizeTier = sizeTier,
			BackLayer = vBack,
			BodyLayer = vBody,
			Body2Layer = vBody2,
			FrontLayer = vFront,
			HasSpark = vBody != "poison",
			HasExhaust = false,
			OverlayLayer = vOverlay
		};
	}

	/// <summary>
	/// Builds an animated, pixel-accurate multi-layer Godot Node2D representing a thrown/placed Isaac bomb.
	/// All layers share the same origin shifted to the visual center of the bomb so scaling, hopping,
	/// and mid-air rotation behave smoothly without drift.
	/// </summary>
	public static Node2D CreateBombVisualNode(
		BombModifiers mods,
		Vector2 globalPos,
		int zIndex,
		BombVariant variantOverride = BombVariant.Auto,
		int? sizeOverride = null,
		bool animateFuse = true)
	{
		ResolvedBombAppearance app = ResolveAppearance(mods, variantOverride, sizeOverride);
		int sz = app.SizeTier;

		Node2D root = new Node2D
		{
			Name = $"IsaacBomb_{app.BodyLayer}_sz{sz}",
			GlobalPosition = globalPos,
			ZIndex = zIndex
		};

		// Shift local Y so the bomb's geometric center sits at root (0,0) while preserving exact .anm2 inter-layer alignment
		float centerShiftY = app.Variant == BombVariant.Rocket
			? 0f
			: (sz >= 2 ? 17f : 13f);

		float frameStep = mods.Fast ? 0.045f : 0.068f;

		// Layer 0a: Rocket exhaust (behind rocket body)
		if (app.HasExhaust)
		{
			Texture2D? exhaustTex = LoadCostumeTexture("exhaust");
			if (exhaustTex != null)
			{
				Rect2[] exhaustFrames = GetExhaustFrames(sz, out Vector2 exhaustPivot);
				Sprite2D exhaustSpr = CreateAnchoredLayer(exhaustTex, exhaustFrames[0], exhaustPivot, Vector2.Zero, centerShiftY, 0);
				root.AddChild(exhaustSpr);
				AttachFrameLoop(exhaustSpr, exhaustFrames, 0.05f);
			}
		}

		// Layer 0b: Back flames (Hot Bombs / Brimstone + Hot wide flames)
		if (app.BackLayer != null)
		{
			Texture2D? backTex = LoadCostumeTexture(app.BackLayer);
			if (backTex != null)
			{
				Rect2[] flameFrames = GetFlameFrames(sz, out Vector2 flamePivot);
				Sprite2D backSpr = CreateAnchoredLayer(backTex, flameFrames[0], flamePivot, Vector2.Zero, centerShiftY, 0);
				root.AddChild(backSpr);
				AttachFrameLoop(backSpr, flameFrames, frameStep);
			}
		}

		// Layer 1: Bomb Body
		Texture2D? bodyTex = LoadCostumeTexture(app.BodyLayer)
			?? LoadCostumeTexture("bomb");
		if (bodyTex != null)
		{
			if (app.BodyLayer == "brimstone")
			{
				Rect2[] brimFrames = GetBrimstoneFrames(sz, out Vector2 brimPivot);
				Sprite2D bodySpr = CreateAnchoredLayer(bodyTex, brimFrames[0], brimPivot, new Vector2(0f, 1f), centerShiftY, 1);
				root.AddChild(bodySpr);
				if (animateFuse)
				{
					// Brimstone bomb pulses between calm (col 0), glowing (col 1), and charged (col 2)
					Rect2[] seq = { brimFrames[0], brimFrames[0], brimFrames[1], brimFrames[0], brimFrames[1], brimFrames[2] };
					AttachFrameLoop(bodySpr, seq, mods.Fast ? 0.07f : 0.12f);
				}
			}
			else if (app.BodyLayer == "rocket")
			{
				Rect2 rocketRect = GetStandardBodyRect(sz, out _, out _);
				Vector2 rocketPivot = sz >= 2 ? new Vector2(24f, 24f) : new Vector2(16f, 16f);
				Sprite2D bodySpr = CreateAnchoredLayer(bodyTex, rocketRect, rocketPivot, Vector2.Zero, centerShiftY, 1);
				root.AddChild(bodySpr);
			}
			else
			{
				Rect2 bodyRect = GetStandardBodyRect(sz, out Vector2 bodyPivot, out Vector2 bodyPos);
				Sprite2D bodySpr = CreateAnchoredLayer(bodyTex, bodyRect, bodyPivot, bodyPos, centerShiftY, 1);
				root.AddChild(bodySpr);
			}
		}

		// Layer 2: Body2 (Bobby-Bomb homing purple glow/reticle)
		if (app.Body2Layer != null)
		{
			Texture2D? homingTex = LoadCostumeTexture(app.Body2Layer);
			if (homingTex != null)
			{
				Rect2[] homingFrames = GetHomingFrames(sz, out Vector2 homingPivot);
				Sprite2D body2Spr = CreateAnchoredLayer(homingTex, homingFrames[0], homingPivot, Vector2.Zero, centerShiftY, 2);
				root.AddChild(body2Spr);
				AttachFrameLoop(body2Spr, homingFrames, frameStep);
			}
		}

		// Layer 3: Front (Sad Bombs tears / Sad + Blood bloody tears)
		if (app.FrontLayer != null)
		{
			Texture2D? tearsTex = LoadCostumeTexture(app.FrontLayer);
			if (tearsTex != null)
			{
				Rect2[] tearFrames = GetTearsFrames(sz, out Vector2 tearPivot);
				Sprite2D frontSpr = CreateAnchoredLayer(tearsTex, tearFrames[0], tearPivot, Vector2.Zero, centerShiftY, 3);
				root.AddChild(frontSpr);
				AttachFrameLoop(frontSpr, tearFrames, frameStep);
			}
		}

		// Layer 4: Spark (burning fuse spark with exact per-body & per-size pivot)
		if (app.HasSpark && animateFuse)
		{
			Texture2D? sparkTex = LoadCostumeTexture("bomb_spark")
				?? EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOMB_SPARK);
			if (sparkTex != null)
			{
				SparkPivot sp = GetSparkPivot(app.BodyLayer, sz);
				Rect2[] sparkFrames = GetSparkFrames();
				Sprite2D sparkSpr = CreateAnchoredLayer(sparkTex, sparkFrames[0], new Vector2(sp.X, sp.Y), new Vector2(0f, 2f), centerShiftY, 4);
				root.AddChild(sparkSpr);
				AttachFrameLoop(sparkSpr, sparkFrames, mods.Fast ? 0.036f : 0.062f);
			}
		}

		// Layer 5: Overlay (Glitter Bombs twinkling star)
		if (app.OverlayLayer != null)
		{
			Texture2D? sparkleTex = LoadCostumeTexture(app.OverlayLayer);
			if (sparkleTex != null)
			{
				GetGlitterSparkleLayout(sz, out Rect2 f0, out Rect2 f1, out float yPos);
				Sprite2D overlaySpr = new Sprite2D
				{
					Texture = sparkleTex,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					RegionEnabled = true,
					RegionRect = f0,
					Centered = true,
					Position = new Vector2(0f, yPos + centerShiftY),
					ZIndex = 5
				};
				root.AddChild(overlaySpr);
				AttachGlitterSparkleLoop(overlaySpr, f0, f1);
			}
		}

		return root;
	}

	/// <summary>
	/// Returns the base scale for a bomb visual node at a given size tier.
	/// Size 2/3 spritesheets are natively 48x48 (1.5x larger than 32x32), so keeping base scale consistent
	/// preserves the authentic 4.5.0 vs 4.6.0 visual ratio from Repentance.
	/// </summary>
	public static float GetDefaultScaleForTier(int sizeTier) => sizeTier switch
	{
		0 => 2.15f,
		1 => 2.80f,
		2 => 2.85f,
		_ => 3.05f
	};

	/// <summary>
	/// Subtle fuse pulse flash colors that complement the authentic sprites without washing them out.
	/// At rest the bomb always returns to Colors.White to preserve pure pixel art colors.
	/// </summary>
	public static (Color pulsePeak, Color pulseHot) GetFuseFlashColors(BombModifiers mods)
	{
		if (mods.Brimstone) return (new Color(2.2f, 0.55f, 0.45f, 1f), new Color(2.6f, 1.35f, 0.9f, 1f));
		if (mods.Ghost) return (new Color(1.45f, 1.95f, 2.35f, 1f), new Color(2.2f, 2.4f, 2.5f, 1f));
		if (mods.BobsCurse) return (new Color(1.35f, 2.15f, 1.05f, 1f), new Color(2.25f, 2.45f, 1.45f, 1f));
		if (mods.Glitter) return (new Color(2.25f, 0.85f, 1.95f, 1f), new Color(2.5f, 1.9f, 2.35f, 1f));
		if (mods.Hot) return (new Color(2.35f, 0.85f, 0.45f, 1f), new Color(2.6f, 1.85f, 0.9f, 1f));
		if (mods.Blood) return (new Color(2.25f, 0.50f, 0.50f, 1f), new Color(2.5f, 1.45f, 1.35f, 1f));
		if (mods.Bobby) return (new Color(1.85f, 0.85f, 2.25f, 1f), new Color(2.35f, 1.85f, 2.45f, 1f));
		return (new Color(2.15f, 0.55f, 0.45f, 1f), new Color(2.4f, 1.95f, 1.45f, 1f));
	}

	/// <summary>
	/// Legacy helper retained for any callers; UI top-bar no longer tints the bomb icon.
	/// </summary>
	public static Color GetBombTint(BombModifiers m) => Colors.White;

	private static Texture2D? LoadCostumeTexture(string costumeName)
	{
		return EmbeddedAssetHelper.LoadTexture($"vfx_bomb_costume_{costumeName}.png");
	}

	private static Sprite2D CreateAnchoredLayer(
		Texture2D tex,
		Rect2 region,
		Vector2 pivot,
		Vector2 anmPos,
		float centerShiftY,
		int localZ)
	{
		return new Sprite2D
		{
			Texture = tex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			RegionEnabled = true,
			RegionRect = region,
			Centered = false,
			Offset = new Vector2(-pivot.X + anmPos.X, -pivot.Y + anmPos.Y + centerShiftY),
			ZIndex = localZ
		};
	}

	private static Rect2 GetStandardBodyRect(int sz, out Vector2 pivot, out Vector2 pos)
	{
		pos = new Vector2(0f, 1f);
		switch (sz)
		{
			case 0:
				pivot = new Vector2(16f, 29f);
				return new Rect2(0f, 0f, 32f, 32f);
			case 1:
				pivot = new Vector2(16f, 29f);
				return new Rect2(0f, 32f, 32f, 32f);
			case 2:
				pivot = new Vector2(24f, 41f);
				return new Rect2(32f, 0f, 48f, 48f);
			default:
				pivot = new Vector2(24f, 41f);
				return new Rect2(80f, 0f, 48f, 48f);
		}
	}

	private static Rect2[] GetBrimstoneFrames(int sz, out Vector2 pivot)
	{
		float y = Math.Clamp(sz, 0, 3) * 32f;
		pivot = new Vector2(24f, 30f);
		return new[]
		{
			new Rect2(0f, y, 48f, 32f),
			new Rect2(48f, y, 48f, 32f),
			new Rect2(96f, y, 48f, 32f)
		};
	}

	private static Rect2[] GetFlameFrames(int sz, out Vector2 pivot)
	{
		switch (sz)
		{
			case 0:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(0f, 0f, 32f, 32f, 5);
			case 1:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(0f, 32f, 32f, 32f, 5);
			case 2:
				pivot = new Vector2(24f, 41f);
				return MakeRowFrames(0f, 64f, 48f, 48f, 5);
			default:
				pivot = new Vector2(24f, 41f);
				return MakeRowFrames(0f, 112f, 48f, 48f, 5);
		}
	}

	private static Rect2[] GetHomingFrames(int sz, out Vector2 pivot)
	{
		switch (sz)
		{
			case 0:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(0f, 0f, 32f, 32f, 4);
			case 1:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(128f, 0f, 32f, 32f, 4);
			case 2:
				pivot = new Vector2(24f, 41f);
				return MakeRowFrames(0f, 32f, 48f, 48f, 4);
			default:
				pivot = new Vector2(24f, 41f);
				return MakeRowFrames(0f, 80f, 48f, 48f, 4);
		}
	}

	private static Rect2[] GetTearsFrames(int sz, out Vector2 pivot)
	{
		switch (sz)
		{
			case 0:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(0f, 0f, 32f, 32f, 6);
			case 1:
				pivot = new Vector2(16f, 29f);
				return MakeRowFrames(0f, 32f, 32f, 32f, 6);
			case 2:
				pivot = new Vector2(24f, 41f);
				return new[]
				{
					new Rect2(0f, 64f, 48f, 48f),
					new Rect2(48f, 64f, 48f, 48f),
					new Rect2(96f, 64f, 48f, 48f),
					new Rect2(144f, 64f, 48f, 48f),
					new Rect2(0f, 112f, 48f, 48f),
					new Rect2(48f, 112f, 48f, 48f)
				};
			default:
				pivot = new Vector2(24f, 41f);
				return new[]
				{
					new Rect2(0f, 160f, 48f, 48f),
					new Rect2(48f, 160f, 48f, 48f),
					new Rect2(96f, 160f, 48f, 48f),
					new Rect2(144f, 160f, 48f, 48f),
					new Rect2(0f, 208f, 48f, 48f),
					new Rect2(48f, 208f, 48f, 48f)
				};
		}
	}

	private static Rect2[] GetExhaustFrames(int sz, out Vector2 pivot)
	{
		switch (sz)
		{
			case 0:
				pivot = new Vector2(18f, 8f);
				return MakeRowFrames(0f, 0f, 16f, 16f, 4);
			case 1:
				pivot = new Vector2(18f, 8f);
				return MakeRowFrames(64f, 0f, 16f, 16f, 4);
			case 2:
				pivot = new Vector2(34f, 16f);
				return MakeRowFrames(0f, 16f, 32f, 32f, 4);
			default:
				pivot = new Vector2(34f, 16f);
				return MakeRowFrames(0f, 48f, 32f, 32f, 4);
		}
	}

	private static Rect2[] GetSparkFrames() => new[]
	{
		new Rect2(0f, 0f, 32f, 32f),
		new Rect2(32f, 0f, 32f, 32f),
		new Rect2(64f, 0f, 32f, 32f),
		new Rect2(96f, 0f, 32f, 32f),
		new Rect2(0f, 32f, 32f, 32f),
		new Rect2(32f, 32f, 32f, 32f),
		new Rect2(64f, 32f, 32f, 32f),
		new Rect2(96f, 32f, 32f, 32f)
	};

	private static SparkPivot GetSparkPivot(string bodyLayer, int sz)
	{
		int idx = Math.Clamp(sz, 0, 3);
		if (SparkPivots.TryGetValue(bodyLayer, out SparkPivot[]? pivots))
		{
			return pivots[idx];
		}
		return SparkPivots["bomb"][idx];
	}

	private static void GetGlitterSparkleLayout(int sz, out Rect2 f0, out Rect2 f1, out float yPos)
	{
		switch (sz)
		{
			case 0:
				f0 = new Rect2(0f, 0f, 16f, 16f);
				f1 = new Rect2(16f, 0f, 16f, 16f);
				yPos = -5f;
				break;
			case 1:
				f0 = new Rect2(0f, 16f, 16f, 16f);
				f1 = new Rect2(16f, 16f, 16f, 16f);
				yPos = -5f;
				break;
			case 2:
				f0 = new Rect2(0f, 32f, 32f, 32f);
				f1 = new Rect2(32f, 32f, 32f, 32f);
				yPos = -8f;
				break;
			default:
				f0 = new Rect2(0f, 64f, 32f, 32f);
				f1 = new Rect2(32f, 64f, 32f, 32f);
				yPos = -8f;
				break;
		}
	}

	private static Rect2[] MakeRowFrames(float startX, float y, float w, float h, int count)
	{
		Rect2[] frames = new Rect2[count];
		for (int i = 0; i < count; i++)
		{
			frames[i] = new Rect2(startX + i * w, y, w, h);
		}
		return frames;
	}

	private static void AttachFrameLoop(Sprite2D spr, Rect2[] frames, float frameDuration)
	{
		if (frames.Length <= 1)
		{
			return;
		}
		Tween t = spr.CreateTween();
		t.SetLoops();
		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 rect = frames[i];
			t.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(spr))
				{
					spr.RegionRect = rect;
				}
			}));
			t.TweenInterval(frameDuration);
		}
	}

	private static void AttachGlitterSparkleLoop(Sprite2D spr, Rect2 f0, Rect2 f1)
	{
		// Authentic 4-phase glitter_sparkle.anm2 twinkle (visible 2 frames / hidden 3 frames at 30fps)
		Tween t = spr.CreateTween();
		t.SetLoops();
		AddSparklePhase(t, spr, f0, flipH: false, flipV: false);
		AddSparklePhase(t, spr, f0, flipH: true, flipV: true);
		AddSparklePhase(t, spr, f1, flipH: false, flipV: true);
		AddSparklePhase(t, spr, f1, flipH: false, flipV: false);
	}

	private static void AddSparklePhase(Tween t, Sprite2D spr, Rect2 rect, bool flipH, bool flipV)
	{
		t.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.RegionRect = rect;
				spr.FlipH = flipH;
				spr.FlipV = flipV;
				spr.Visible = true;
			}
		}));
		t.TweenInterval(0.075f);
		t.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.Visible = false;
			}
		}));
		t.TweenInterval(0.10f);
	}
}
