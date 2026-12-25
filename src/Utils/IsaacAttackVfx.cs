using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Utils;

public enum StatusTearKind
{
	Booger,
	Egg,
	DarkMatter,
	Tar,
	Poison,
	Web,
	BloodSplatter
}

/// <summary>
/// Original Binding of Isaac: Repentance attack, status, familiar, and defense VFX player.
/// Strictly uses original lossless extracted sprites and WAV SFX embedded in the assembly.
/// </summary>
internal static class IsaacAttackVfx
{
	private static readonly Rect2 RegularTearRegion = new Rect2(128, 0, 32, 32);

	private static readonly string[] TechXRingWavs = { AudioClipIds.SFX_TECH_X_RING_1, AudioClipIds.SFX_TECH_X_RING_2 };
	private static readonly string[] TechZeroZapWavs = { AudioClipIds.SFX_TECH_ZERO_ZAP_1, AudioClipIds.SFX_TECH_ZERO_ZAP_2 };
	private static readonly string[] SpiritSwordWavs = { AudioClipIds.SFX_SPIRIT_SWORD_SPIN_1, AudioClipIds.SFX_SPIRIT_SWORD_SPIN_2 };
	private static readonly string[] ScytheSwipeWavs = { AudioClipIds.SFX_SCYTHE_SWIPE_1, AudioClipIds.SFX_SCYTHE_SWIPE_2 };
	private static readonly string[] AngelBlastWavs = { AudioClipIds.SFX_ANGEL_BLAST_1, AudioClipIds.SFX_ANGEL_BLAST_2 };
	private static readonly string[] SplatterWavs = { AudioClipIds.SFX_SPLATTER_1, AudioClipIds.SFX_SPLATTER_2 };
	private static readonly string[] BoneBreakWavs = { AudioClipIds.SFX_BONE_BREAK_1, AudioClipIds.SFX_BONE_BREAK_2 };
	private static readonly string[] IpecacFireWavs = { AudioClipIds.SFX_IPECAC_FIRE_1, AudioClipIds.SFX_IPECAC_FIRE_2 };

	// 007.002_thin red laser.anm2 (2048x64, Laser0 body 32x64 + cap 32x16)
	private static readonly Rect2[] TechLaserBodyFrames =
	{
		new Rect2(0, 0, 32, 64),
		new Rect2(32, 0, 32, 64),
		new Rect2(64, 0, 32, 64)
	};

	private static readonly Rect2[] TechLaserCapFrames =
	{
		new Rect2(1024, 0, 32, 16),
		new Rect2(1056, 0, 32, 16),
		new Rect2(1088, 0, 32, 16)
	};

	// 1000.050_laserimpact.anm2 / effect_050_techimpact.png (128x128, 32x32 frames)
	private static readonly Rect2[] TechImpactFrames =
	{
		new Rect2(0, 0, 32, 32),
		new Rect2(32, 0, 32, 32),
		new Rect2(64, 0, 32, 32),
		new Rect2(96, 0, 32, 32),
		new Rect2(0, 32, 32, 32)
	};

	// 007.001.003_dark ring.anm2 / effect_darkring.png (128x64, 4 boiling black brimstone frames 32x64)
	private static readonly Rect2[] DarkRingFrames =
	{
		new Rect2(0, 0, 32, 64),
		new Rect2(32, 0, 32, 64),
		new Rect2(64, 0, 32, 64),
		new Rect2(96, 0, 32, 64)
	};

	// 008.010_spirit sword.anm2 Layer 1 swing arc (96x96)
	private static readonly Rect2[] SpiritSwordArcFrames =
	{
		new Rect2(128, 0, 96, 96),
		new Rect2(224, 0, 96, 96),
		new Rect2(320, 0, 96, 96),
		new Rect2(416, 0, 96, 96)
	};

	// 1000.031_dr. fetus rocket.anm2 / effect_035_missile.png (64x64, 2 falling frames 32x64)
	private static readonly Rect2[] EpicFetusMissileFrames =
	{
		new Rect2(0, 0, 32, 64),
		new Rect2(32, 0, 32, 64)
	};

	// 1000.016_poof02_holymantle.anm2 (256x128, 9 frames 64x64)
	private static readonly (Rect2 Region, float DelaySec)[] HolyMantlePoofFrames =
	{
		(new Rect2(0, 0, 64, 64), 1f / 30f),
		(new Rect2(64, 0, 64, 64), 1f / 30f),
		(new Rect2(128, 0, 64, 64), 1f / 30f),
		(new Rect2(192, 0, 64, 64), 2f / 30f),
		(new Rect2(0, 64, 64, 64), 3f / 30f),
		(new Rect2(64, 64, 64, 64), 2f / 30f),
		(new Rect2(128, 64, 64, 64), 2f / 30f),
		(new Rect2(192, 64, 64, 64), 2f / 30f),
		(new Rect2(192, 64, 64, 64), 1f / 30f)
	};

	// 1000.002_blood explosion.anm2 (1024x512, Poof 64x64)
	private static readonly Rect2[] BloodExplosionFrames =
	{
		new Rect2(320, 0, 64, 64),
		new Rect2(384, 0, 64, 64),
		new Rect2(448, 0, 64, 64),
		new Rect2(512, 0, 64, 64),
		new Rect2(320, 64, 64, 64),
		new Rect2(384, 64, 64, 64),
		new Rect2(448, 64, 64, 64),
		new Rect2(512, 64, 64, 64)
	};

	// 007.010_electric laser.anm2 (256x64, Laser 4 frames 32x64)
	private static readonly Rect2[] ElectricLaserFrames =
	{
		new Rect2(0, 0, 32, 64),
		new Rect2(32, 0, 32, 64),
		new Rect2(64, 0, 32, 64),
		new Rect2(96, 0, 32, 64)
	};

	// 1000.147_fire jet.anm2 (480x96, 10 frames 48x96)
	private static readonly Rect2[] FireJetFrames =
	{
		new Rect2(0, 0, 48, 96),
		new Rect2(48, 0, 48, 96),
		new Rect2(96, 0, 48, 96),
		new Rect2(144, 0, 48, 96),
		new Rect2(192, 0, 48, 96),
		new Rect2(240, 0, 48, 96),
		new Rect2(288, 0, 48, 96),
		new Rect2(336, 0, 48, 96),
		new Rect2(384, 0, 48, 96),
		new Rect2(432, 0, 48, 96)
	};

	// 1000.010_blue flame.anm2 (256x96, 6 frames 48x48)
	private static readonly Rect2[] BlueFlameFrames =
	{
		new Rect2(0, 0, 48, 48),
		new Rect2(48, 0, 48, 48),
		new Rect2(96, 0, 48, 48),
		new Rect2(144, 0, 48, 48),
		new Rect2(192, 0, 48, 48),
		new Rect2(0, 48, 48, 48)
	};

	// 1000.107_blackhole.anm2 (192x200, Init + Idle 64x50)
	private static readonly Rect2[] BlackHoleFrames =
	{
		new Rect2(0, 0, 64, 50),
		new Rect2(64, 0, 64, 50),
		new Rect2(128, 0, 64, 50),
		new Rect2(0, 50, 64, 50),
		new Rect2(64, 50, 64, 50),
		new Rect2(128, 50, 64, 50),
		new Rect2(0, 100, 64, 50),
		new Rect2(64, 100, 64, 50),
		new Rect2(128, 100, 64, 50),
		new Rect2(0, 150, 64, 50)
	};

	// 002.008_scythe tear.anm2 (640x768, Rotate6 128x128)
	private static readonly Rect2[] ScytheFrames =
	{
		new Rect2(0, 0, 128, 128),
		new Rect2(128, 0, 128, 128),
		new Rect2(256, 0, 128, 128),
		new Rect2(384, 0, 128, 128),
		new Rect2(512, 0, 128, 128),
		new Rect2(0, 128, 128, 128),
		new Rect2(128, 128, 128, 128),
		new Rect2(256, 128, 128, 128),
		new Rect2(384, 128, 128, 128),
		new Rect2(512, 128, 128, 128)
	};

	// 008.010_spirit sword.anm2 (512x192, AttackRight 64x32)
	private static readonly Rect2[] SpiritSwordFrames =
	{
		new Rect2(64, 32, 64, 32),
		new Rect2(0, 0, 64, 32),
		new Rect2(0, 0, 64, 32),
		new Rect2(0, 32, 64, 32),
		new Rect2(0, 32, 64, 32)
	};

	// 1000.203_spawn pentagram.anm2 (704x64, Summon 64x64)
	private static readonly Rect2[] PentagramFrames =
	{
		new Rect2(0, 0, 64, 64),
		new Rect2(64, 0, 64, 64),
		new Rect2(128, 0, 64, 64),
		new Rect2(192, 0, 64, 64),
		new Rect2(256, 0, 64, 64),
		new Rect2(320, 0, 64, 64),
		new Rect2(384, 0, 64, 64),
		new Rect2(448, 0, 64, 64),
		new Rect2(576, 0, 64, 64),
		new Rect2(640, 0, 64, 64)
	};

	// 002.020_coin tear.anm2 (192x192, Rotate1 32x32)
	private static readonly Rect2[] CoinTearFrames =
	{
		new Rect2(0, 0, 32, 32),
		new Rect2(32, 0, 32, 32),
		new Rect2(64, 0, 32, 32),
		new Rect2(96, 0, 32, 32),
		new Rect2(128, 0, 32, 32),
		new Rect2(160, 0, 32, 32)
	};

	// 1000.124_tar bubble.anm2 (64x128, Bubble1 16x16)
	private static readonly Rect2[] TarBubbleFrames =
	{
		new Rect2(0, 0, 16, 16),
		new Rect2(16, 0, 16, 16),
		new Rect2(32, 0, 16, 16),
		new Rect2(48, 0, 16, 16),
		new Rect2(0, 16, 16, 16),
		new Rect2(16, 16, 16, 16),
		new Rect2(32, 16, 16, 16),
		new Rect2(48, 16, 16, 16)
	};

	// 003.231_abyss_locust.anm2 base.png (64x32, 2 wing frames 32x32)
	private static readonly Rect2[] AbyssLocustFrames =
	{
		new Rect2(0, 0, 32, 32),
		new Rect2(32, 0, 32, 32)
	};

	// 002.006_dark matter tear.anm2 (256x128, MoveVert 64x64)
	private static readonly Rect2[] DarkMatterFrames =
	{
		new Rect2(0, 0, 64, 64),
		new Rect2(64, 0, 64, 64),
		new Rect2(128, 0, 64, 64),
		new Rect2(192, 0, 64, 64)
	};

	private static bool CanPlay()
	{
		return !TestMode.IsOn && !NonInteractiveMode.IsActive;
	}

	private static Node? GetCombatVfxParent()
	{
		NCombatRoom? room = NCombatRoom.Instance;
		if (room != null && GodotObject.IsInstanceValid(room))
		{
			return room.CombatVfxContainer ?? (Node)room;
		}
		return null;
	}

	internal static Vector2 GetCreatureCenter(Creature? creature, Vector2 fallback)
	{
		if (creature == null)
		{
			return fallback;
		}
		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? node = room?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node))
		{
			return node.VfxSpawnPosition;
		}
		return fallback;
	}

	private static Vector2 GetCreatureFeet(Creature? creature, Vector2 fallback)
	{
		if (creature == null)
		{
			return fallback;
		}
		NCombatRoom? room = NCombatRoom.Instance;
		NCreature? node = room?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node))
		{
			return node.GetBottomOfHitbox();
		}
		return fallback;
	}

	private static Sprite2D MakePixelSprite(Texture2D tex, Vector2 pos, int zIndex = 120, Rect2? region = null)
	{
		Sprite2D sprite = new Sprite2D
		{
			Texture = tex,
			GlobalPosition = pos,
			ZIndex = zIndex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Centered = true
		};
		if (region.HasValue)
		{
			sprite.RegionEnabled = true;
			sprite.RegionRect = region.Value;
		}
		return sprite;
	}

	private static void PlayFrameSequence(Sprite2D sprite, Rect2[] frames, double frameSec, bool fadeTail = true, Color? baseColor = null)
	{
		Color c = baseColor ?? sprite.Modulate;
		Tween tw = sprite.CreateTween();
		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 r = frames[i];
			float alpha = (fadeTail && i >= frames.Length - 2)
				? c.A * (1f - (i - (frames.Length - 3)) / 3f)
				: c.A;
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.RegionRect = r;
					sprite.Modulate = new Color(c.R, c.G, c.B, Math.Max(0f, alpha));
				}
			}));
			tw.TweenInterval(frameSec);
		}
		tw.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(sprite))
			{
				sprite.QueueFree();
			}
		}));
	}

	private static void FreeLater(Tween t, Node node)
	{
		t.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(node))
			{
				node.QueueFree();
			}
		}));
	}

	// =========================================================================
	// Existing VFX Methods (fixed SFX/sprites where mismatched)
	// =========================================================================

	private static void PlayTechImpactSpark(Vector2 pos, float scale = 2.4f, Color? tint = null)
	{
		Node? parent = GetCombatVfxParent();
		Texture2D? impactTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TECH_IMPACT);
		if (parent == null || impactTex == null)
		{
			RelicPresentationHelper.PlayPoofSmallAtPosition(pos, tint ?? new Color(1.0f, 0.25f, 0.22f, 0.92f), 1.25f);
			return;
		}
		Sprite2D spark = MakePixelSprite(impactTex, pos, 136, TechImpactFrames[0]);
		spark.Scale = new Vector2(scale, scale);
		Color c = tint ?? Colors.White;
		spark.Modulate = c;
		parent.AddChild(spark);
		PlayFrameSequence(spark, TechImpactFrames, 0.042, fadeTail: true, c);
	}

	/// <summary>
	/// Builds an authentic hollow Repentance ring laser (Tech X electric red ring or Maw of the Void / Lil Abaddon black brimstone ring)
	/// by tiling animated 32x64 laser segments seamlessly around a circle.
	/// </summary>
	private static Node2D CreateRingLaserNode(
		Texture2D tex,
		Rect2[] frames,
		Vector2 center,
		float radiusPx,
		float thicknessScale,
		Color tint,
		double frameSec = 0.042,
		int segmentCount = 28,
		int zIndex = 134)
	{
		Node2D root = new Node2D
		{
			Name = "IsaacAuthenticLaserRing",
			GlobalPosition = center,
			ZIndex = zIndex,
			Modulate = tint
		};

		float circumference = Mathf.Tau * Math.Max(16f, radiusPx);
		float segArc = circumference / Math.Max(8, segmentCount);
		float scaleY = Math.Max(0.22f, (segArc * 1.22f) / 64f);
		List<Sprite2D> segments = new List<Sprite2D>(segmentCount);

		for (int i = 0; i < segmentCount; i++)
		{
			float angle = (Mathf.Tau * i) / segmentCount;
			Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radiusPx;
			Sprite2D seg = new Sprite2D
			{
				Texture = tex,
				RegionEnabled = true,
				RegionRect = frames[i % frames.Length],
				Centered = true,
				Position = offset,
				Rotation = angle,
				Scale = new Vector2(thicknessScale, scaleY),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			root.AddChild(seg);
			segments.Add(seg);
		}

		if (frames.Length > 1)
		{
			int frameIdx = 0;
			Tween anim = root.CreateTween();
			anim.SetLoops();
			anim.TweenCallback(Callable.From(() =>
			{
				if (!GodotObject.IsInstanceValid(root)) return;
				frameIdx = (frameIdx + 1) % frames.Length;
				for (int i = 0; i < segments.Count; i++)
				{
					Sprite2D s = segments[i];
					if (GodotObject.IsInstanceValid(s))
					{
						s.RegionRect = frames[(frameIdx + i) % frames.Length];
					}
				}
			}));
			anim.TweenInterval(frameSec);
		}

		return root;
	}

	private static void SpawnAuthenticTechBeam(Vector2 start, Vector2 end, float widthScale, Color tint, bool extendPastEnd = true)
	{
		Node? parent = GetCombatVfxParent();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TECH_LASER)
			?? EmbeddedAssetHelper.LoadTexture("vfx_technology_tear.png");
		if (parent == null || tex == null)
		{
			return;
		}

		Vector2 dir = end - start;
		if (dir.LengthSquared() < 1f) dir = Vector2.Right;
		float angle = dir.Angle();
		Vector2 unit = dir.Normalized();
		float dist = extendPastEnd ? Math.Max(dir.Length() + 420f, 760f) : Math.Max(dir.Length(), 120f);

		Node2D beamRoot = new Node2D
		{
			Name = "IsaacAuthenticTechBeam",
			GlobalPosition = start,
			Rotation = angle,
			ZIndex = 133,
			Modulate = tint
		};
		parent.AddChild(beamRoot);

		bool isTechSheet = tex.GetWidth() >= 1120 && tex.GetHeight() >= 64;
		float segStep = 64f * 1.35f;
		int segCount = Math.Max(1, (int)Math.Ceiling(dist / segStep));
		List<Sprite2D> segs = new List<Sprite2D>(segCount);

		for (int i = 0; i < segCount; i++)
		{
			float segCenterX = (i + 0.5f) * segStep;
			float rem = dist - i * segStep;
			float segScaleY = rem < segStep ? Math.Max(0.2f, rem / 64f) : 1.38f;
			if (rem < segStep) segCenterX = i * segStep + rem * 0.5f;

			Sprite2D seg = new Sprite2D
			{
				Texture = tex,
				RegionEnabled = isTechSheet,
				RegionRect = isTechSheet ? TechLaserBodyFrames[i % TechLaserBodyFrames.Length] : new Rect2(0, 0, tex.GetWidth(), tex.GetHeight()),
				Centered = true,
				Position = new Vector2(segCenterX, 0f),
				Rotation = -Mathf.Pi * 0.5f,
				Scale = new Vector2(widthScale, segScaleY),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			beamRoot.AddChild(seg);
			segs.Add(seg);
		}

		Sprite2D? cap = null;
		if (isTechSheet)
		{
			cap = new Sprite2D
			{
				Texture = tex,
				RegionEnabled = true,
				RegionRect = TechLaserCapFrames[0],
				Centered = true,
				Position = new Vector2(8f, 0f),
				Rotation = -Mathf.Pi * 0.5f,
				Scale = new Vector2(widthScale * 1.15f, 1.35f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			beamRoot.AddChild(cap);
		}

		if (isTechSheet)
		{
			int f = 0;
			Tween flick = beamRoot.CreateTween();
			flick.SetLoops(6);
			flick.TweenCallback(Callable.From(() =>
			{
				if (!GodotObject.IsInstanceValid(beamRoot)) return;
				f = (f + 1) % TechLaserBodyFrames.Length;
				for (int i = 0; i < segs.Count; i++)
				{
					if (GodotObject.IsInstanceValid(segs[i]))
					{
						segs[i].RegionRect = TechLaserBodyFrames[(f + i) % TechLaserBodyFrames.Length];
					}
				}
				if (cap != null && GodotObject.IsInstanceValid(cap))
				{
					cap.RegionRect = TechLaserCapFrames[f % TechLaserCapFrames.Length];
				}
			}));
			flick.TweenInterval(0.038);
		}

		Tween t = beamRoot.CreateTween();
		t.TweenProperty(beamRoot, "scale:y", 1.25f, 0.04).SetEase(Tween.EaseType.Out);
		t.TweenInterval(0.09);
		t.TweenProperty(beamRoot, "scale:y", 0.08f, 0.14).SetEase(Tween.EaseType.In);
		t.Parallel().TweenProperty(beamRoot, "modulate:a", 0f, 0.14);
		FreeLater(t, beamRoot);
	}

	public static void PlayTechnologyLaser(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Vector2 start = GetCreatureCenter(actor, new Vector2(400f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1300f, 520f));

			RelicPresentationHelper.PlayEmbeddedSfxVariant(
				new[] { "sfx_tech_shot.wav", "sfx_tech_shot_strong.wav" },
				0.58f,
				1.0f + (EmbeddedAssetHelper.NextVisualInt(11) - 5) * 0.015f,
				45);

			SpawnAuthenticTechBeam(start, end, widthScale: 1.55f, new Color(1.0f, 0.92f, 0.92f, 0.98f), extendPastEnd: true);
			PlayTechImpactSpark(end, 2.5f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTechnologyLaser failed: {ex.Message}");
		}
	}

	public static void PlayTechXRing(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? techTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TECH_LASER);
			if (parent == null || techTex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			RelicPresentationHelper.PlayEmbeddedSfxVariant(TechXRingWavs, 0.58f, 1.04f, 60);

			Node2D ring = CreateRingLaserNode(techTex, TechLaserBodyFrames, center, radiusPx: 118f, thicknessScale: 1.75f, new Color(1.0f, 0.92f, 0.92f, 0.98f), frameSec: 0.04, segmentCount: 36, zIndex: 134);
			ring.Scale = new Vector2(0.38f, 0.38f);
			parent.AddChild(ring);

			Tween t = ring.CreateTween();
			t.TweenProperty(ring, "scale", new Vector2(1.55f, 1.55f), 0.34).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(ring, "rotation", 1.2f, 0.32);
			t.TweenProperty(ring, "modulate:a", 0f, 0.14);
			FreeLater(t, ring);

			PlayTechImpactSpark(center, 2.2f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTechXRing failed: {ex.Message}");
		}
	}

	public static void PlayGodheadAuraBurst(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			PlayGodheadHomingHaloShot(null, target, new[] { target });
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayGodheadAuraBurst failed: {ex.Message}");
		}
	}

	public static void PlayRevelationBeam(IReadOnlyList<Creature> enemies)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? beamTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_lightbeam.png");
			Texture2D? impactTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_lightbeam_impact.png");
			if (parent == null || beamTex == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx("sfx_revelation_beam.wav", 0.62f, 1.0f, 120);

			foreach (Creature enemy in enemies)
			{
				if (enemy == null || !enemy.IsAlive)
				{
					continue;
				}
				Vector2 pos = GetCreatureCenter(enemy, new Vector2(1280f, 520f));

				Sprite2D beam = MakePixelSprite(beamTex, new Vector2(pos.X, pos.Y - 260f), 135, new Rect2(416, 0, 32, 64));
				beam.Scale = new Vector2(2.0f, 11.0f);
				beam.Modulate = new Color(1.0f, 0.98f, 0.85f, 0.95f);
				parent.AddChild(beam);

				Tween bt = beam.CreateTween();
				bt.TweenProperty(beam, "scale:x", 3.2f, 0.08);
				bt.TweenProperty(beam, "scale:x", 0.4f, 0.34);
				bt.Parallel().TweenProperty(beam, "modulate:a", 0f, 0.34);
				FreeLater(bt, beam);

				if (impactTex != null)
				{
					Sprite2D impact = MakePixelSprite(impactTex, pos, 136, new Rect2(0, 0, 64, 64));
					impact.Scale = new Vector2(1.6f, 1.6f);
					impact.Modulate = new Color(1.0f, 0.98f, 0.88f, 1f);
					parent.AddChild(impact);

					Tween it = impact.CreateTween();
					it.TweenProperty(impact, "scale", new Vector2(3.4f, 2.8f), 0.28);
					it.Parallel().TweenProperty(impact, "modulate:a", 0f, 0.28);
					FreeLater(it, impact);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayRevelationBeam failed: {ex.Message}");
		}
	}

	public static void PlayTammysHeadBarrage(Creature? actor)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture("vfx_isaac_bullet_atlas.png");
			if (parent == null || atlas == null)
			{
				return;
			}

			Vector2 origin = GetCreatureCenter(actor, new Vector2(460f, 520f));
			RelicPresentationHelper.PlayEmbeddedSfx("sfx_godhead_tears.wav", 0.65f, 0.95f, 60);

			const int count = 10;
			for (int i = 0; i < count; i++)
			{
				float angle = (Mathf.Tau / count) * i;
				Vector2 dest = origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 680f;

				Sprite2D tear = MakePixelSprite(atlas, origin, 129, RegularTearRegion);
				tear.Scale = new Vector2(2.1f, 2.1f);
				tear.Modulate = new Color(0.85f, 0.97f, 1.0f, 1f);
				parent.AddChild(tear);

				Tween t = tear.CreateTween();
				t.TweenProperty(tear, "global_position", dest, 0.42).SetTrans(Tween.TransitionType.Linear);
				t.Parallel().TweenProperty(tear, "modulate:a", 0.0f, 0.42);
				FreeLater(t, tear);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTammysHeadBarrage failed: {ex.Message}");
		}
	}

	public static void PlayCSectionFetusShot(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture("vfx_c_section_fetus.png");
			if (parent == null || tex == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.42f, 1.06f, 65);
			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));

			int fw = Math.Min(24, tex.GetWidth());
			int fh = tex.GetHeight();
			int fcount = Math.Max(1, tex.GetWidth() / fw);
			Sprite2D fetus = MakePixelSprite(tex, start, 131, new Rect2(0, 0, fw, fh));
			fetus.Scale = new Vector2(2.3f, 2.3f);
			parent.AddChild(fetus);

			Tween anim = fetus.CreateTween();
			for (int f = 0; f < 6; f++)
			{
				int idx = f % fcount;
				anim.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(fetus))
					{
						fetus.RegionRect = new Rect2(idx * fw, 0, fw, fh);
					}
				}));
				anim.TweenInterval(0.06);
			}

			Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -90f - EmbeddedAssetHelper.NextVisualInt(60));
			Tween t = fetus.CreateTween();
			t.TweenProperty(fetus, "global_position", mid, 0.18).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(fetus, "rotation", 0.35f, 0.18);
			t.TweenProperty(fetus, "global_position", end, 0.18).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
			t.Parallel().TweenProperty(fetus, "rotation", -0.25f, 0.18);
			t.TweenCallback(Callable.From(() =>
			{
				RelicPresentationHelper.PlayPoofSmallAtPosition(end, new Color(1.0f, 0.72f, 0.72f, 0.95f), 1.4f);
				if (GodotObject.IsInstanceValid(fetus))
				{
					fetus.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayCSectionFetusShot failed: {ex.Message}");
		}
	}

	public static void PlayHolyMantleBreak(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HOLY_MANTLE_BREAK, 0.78f, 1.0f, 80);
			Node? parent = GetCombatVfxParent();
			Texture2D? poofTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_HOLY_MANTLE_POOF);
			if (parent == null || poofTex == null)
			{
				return;
			}

			Vector2 pos = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Sprite2D poof = MakePixelSprite(poofTex, pos, 142, HolyMantlePoofFrames[0].Region);
			poof.Scale = new Vector2(3.6f, 3.6f);
			poof.Modulate = new Color(0.86f, 0.96f, 1.0f, 0.96f);
			parent.AddChild(poof);

			Tween tw = poof.CreateTween();
			for (int i = 0; i < HolyMantlePoofFrames.Length; i++)
			{
				var frame = HolyMantlePoofFrames[i];
				float alpha = i >= HolyMantlePoofFrames.Length - 2 ? 0.45f : 0.96f;
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(poof))
					{
						poof.RegionRect = frame.Region;
						poof.Modulate = new Color(0.86f, 0.96f, 1.0f, alpha);
					}
				}));
				tw.TweenInterval(frame.DelaySec);
			}
			FreeLater(tw, poof);
			NGame.Instance?.ScreenShake(ShakeStrength.Weak, ShakeDuration.Short);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayHolyMantleBreak failed: {ex.Message}");
		}
	}

	public static void PlayHolyMantleReady(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_COSTUME_HOLY_MANTLE_GLOW)
				?? EmbeddedAssetHelper.LoadTexture("vfx_holy_mantle_shield.png");
			if (parent == null || tex == null)
			{
				return;
			}
			Vector2 pos = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Sprite2D shield = MakePixelSprite(tex, pos, 138);
			shield.Scale = new Vector2(3.4f, 3.4f);
			shield.Modulate = new Color(0.76f, 0.94f, 1.0f, 0.80f);
			parent.AddChild(shield);

			Tween t = shield.CreateTween();
			t.TweenProperty(shield, "scale", new Vector2(4.5f, 4.5f), 0.35);
			t.Parallel().TweenProperty(shield, "modulate:a", 0f, 0.35);
			FreeLater(t, shield);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayHolyMantleReady failed: {ex.Message}");
		}
	}

	// =========================================================================
	// v2.5.1 New Authentic Isaac VFX & SFX Players
	// =========================================================================

	public static void PlayBlackBrimstoneRingAt(Vector2 center, float baseRadius = 115f, float maxScale = 2.65f, float thicknessScale = 1.95f, float holdSec = 0.24f, bool shake = true)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_MAW_OF_THE_VOID, 0.72f, 1.0f, 90);
			Node? parent = GetCombatVfxParent();
			Texture2D? darkTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_DARK_RING);
			if (parent == null || darkTex == null)
			{
				return;
			}

			Node2D ring = CreateRingLaserNode(
				darkTex,
				DarkRingFrames,
				center,
				radiusPx: baseRadius,
				thicknessScale: thicknessScale,
				tint: new Color(1.0f, 1.0f, 1.0f, 0.98f),
				frameSec: 0.044,
				segmentCount: 30,
				zIndex: 135);
			ring.Scale = new Vector2(0.32f, 0.32f);
			parent.AddChild(ring);

			CpuParticles2D smoke = new CpuParticles2D
			{
				Position = Vector2.Zero,
				Amount = 22,
				Lifetime = 0.45,
				OneShot = true,
				Explosiveness = 0.85f,
				Spread = 180f,
				InitialVelocityMin = 120f,
				InitialVelocityMax = 340f,
				ScaleAmountMin = 5f,
				ScaleAmountMax = 11f,
				Color = new Color(0.08f, 0.04f, 0.10f, 0.90f),
				Emitting = true
			};
			ring.AddChild(smoke);

			Tween t = ring.CreateTween();
			t.TweenProperty(ring, "scale", new Vector2(maxScale, maxScale), 0.20).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(ring, "rotation", -0.75f, 0.20 + holdSec);
			t.TweenInterval(holdSec);
			t.TweenProperty(ring, "scale", new Vector2(maxScale * 1.15f, maxScale * 1.15f), 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			t.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.16);
			FreeLater(t, ring);

			if (shake)
			{
				NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayBlackBrimstoneRingAt failed: {ex.Message}");
		}
	}

	public static void PlayMawOfTheVoidRing(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		Vector2 center = GetCreatureCenter(actor, new Vector2(560f, 520f));
		PlayBlackBrimstoneRingAt(center, baseRadius: 120f, maxScale: 3.1f, thicknessScale: 2.1f, holdSec: 0.26f, shake: true);
	}

	public static void PlayOcularRiftVortex(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_OCULAR_RIFT_PORTAL, 0.62f, 1.0f, 110);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BLACKHOLE)
				?? EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_OCULAR_RIFT);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			Sprite2D rift = MakePixelSprite(tex, center, 132, BlackHoleFrames[0]);
			rift.Scale = new Vector2(2.6f, 2.6f);
			rift.Modulate = new Color(0.82f, 0.42f, 1.0f, 0.95f);
			parent.AddChild(rift);

			Tween spin = rift.CreateTween();
			spin.TweenProperty(rift, "rotation", Mathf.Tau * 0.9f, 0.56);
			spin.Parallel().TweenProperty(rift, "scale", new Vector2(3.6f, 3.6f), 0.25);
			spin.Chain().TweenProperty(rift, "scale", new Vector2(0.4f, 0.4f), 0.26);
			PlayFrameSequence(rift, BlackHoleFrames, 0.048, fadeTail: true, new Color(0.82f, 0.42f, 1.0f, 0.95f));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayOcularRiftVortex failed: {ex.Message}");
		}
	}

	public static void PlayElectricArc(Creature? from, Creature? to, bool redVariant)
	{
		if (!CanPlay() || to == null)
		{
			return;
		}
		try
		{
			if (redVariant)
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(TechZeroZapWavs, 0.56f, 1.0f + (EmbeddedAssetHelper.NextVisualInt(9) - 4) * 0.02f, 55);
			}
			else
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_JACOBS_LADDER_LASER, 0.52f, 1.05f, 60);
			}

			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_ELECTRIC_LASER);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 start = GetCreatureCenter(from, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(to, new Vector2(1280f, 520f));
			Vector2 dir = end - start;
			float angle = dir.Angle() - Mathf.Pi * 0.5f;
			float dist = Math.Max(dir.Length(), 120f);

			Sprite2D arc = MakePixelSprite(tex, start, 134, ElectricLaserFrames[0]);
			arc.Centered = false;
			arc.Offset = new Vector2(-16f, 0f);
			arc.Rotation = angle;
			arc.Scale = new Vector2(1.45f, dist / 64f);
			Color tint = redVariant ? new Color(1.0f, 0.25f, 0.25f, 0.98f) : new Color(0.75f, 0.94f, 1.0f, 0.98f);
			arc.Modulate = tint;
			parent.AddChild(arc);

			PlayFrameSequence(arc, ElectricLaserFrames, 0.055, fadeTail: true, tint);
			RelicPresentationHelper.PlayPoofSmallAtPosition(end, tint, 1.15f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayElectricArc failed: {ex.Message}");
		}
	}

	public static void PlaySpiritSwordSlash(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(SpiritSwordWavs, 0.68f, 1.0f, 65);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SPIRIT_SWORD);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 pos = GetCreatureCenter(target, new Vector2(1280f, 520f));
			Sprite2D slash = MakePixelSprite(tex, pos + new Vector2(-36f, 0f), 136, SpiritSwordFrames[0]);
			slash.Scale = new Vector2(3.8f, 3.8f);
			slash.Rotation = -0.35f;
			slash.Modulate = new Color(0.85f, 0.96f, 1.0f, 0.98f);
			parent.AddChild(slash);

			Tween move = slash.CreateTween();
			move.TweenProperty(slash, "rotation", 0.65f, 0.18).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			move.Parallel().TweenProperty(slash, "global_position:x", pos.X + 42f, 0.18);
			PlayFrameSequence(slash, SpiritSwordFrames, 0.04, fadeTail: true, new Color(0.85f, 0.96f, 1.0f, 0.98f));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySpiritSwordSlash failed: {ex.Message}");
		}
	}

	public static void PlayDeathsTouchScytheSweep(Creature? actor, IReadOnlyList<Creature> targets)
	{
		if (!CanPlay() || targets == null || targets.Count == 0)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(ScytheSwipeWavs, 0.68f, 1.0f, 70);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SCYTHE_TEAR);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			foreach (Creature target in targets)
			{
				if (target == null || !target.IsAlive)
				{
					continue;
				}
				Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
				Sprite2D scythe = MakePixelSprite(tex, start, 134, ScytheFrames[0]);
				scythe.Scale = new Vector2(1.45f, 1.45f);
				scythe.Modulate = new Color(0.95f, 0.95f, 1.0f, 0.96f);
				parent.AddChild(scythe);

				Tween move = scythe.CreateTween();
				move.TweenProperty(scythe, "global_position", end + new Vector2(80f, 0f), 0.32).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				PlayFrameSequence(scythe, ScytheFrames, 0.032, fadeTail: true);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayDeathsTouchScytheSweep failed: {ex.Message}");
		}
	}

	public static void PlayTrisagionWave(Creature? actor, IReadOnlyList<Creature> enemies)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(AngelBlastWavs, 0.60f, 1.08f, 75);
			Node? parent = GetCombatVfxParent();
			Texture2D? beamTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_LIGHTBEAM);
			if (parent == null || beamTex == null)
			{
				return;
			}

			Vector2 start = GetCreatureCenter(actor, new Vector2(420f, 520f));
			Vector2 end = GetCreatureCenter(enemies[enemies.Count - 1], new Vector2(1420f, 520f));
			Vector2 dir = end - start;
			float angle = dir.Angle() - Mathf.Pi * 0.5f;
			float dist = Math.Max(dir.Length() + 360f, 900f);

			CanvasItemMaterial addMat = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
			Sprite2D beam = MakePixelSprite(beamTex, start, 134, new Rect2(416, 0, 32, 64));
			beam.Centered = false;
			beam.Offset = new Vector2(-16f, 0f);
			beam.Rotation = angle;
			beam.Scale = new Vector2(2.6f, dist / 64f);
			beam.Material = addMat;
			beam.Modulate = new Color(1.0f, 0.98f, 0.84f, 0.92f);
			parent.AddChild(beam);

			Tween t = beam.CreateTween();
			t.TweenProperty(beam, "scale:x", 4.2f, 0.08);
			t.TweenProperty(beam, "scale:x", 0.5f, 0.28);
			t.Parallel().TweenProperty(beam, "modulate:a", 0f, 0.28);
			FreeLater(t, beam);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTrisagionWave failed: {ex.Message}");
		}
	}

	public static void PlayHaemolacriaBurst(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.62f, 0.94f, 55);
			Node? parent = GetCombatVfxParent();
			Texture2D? bloodTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BLOOD_EXPLOSION);
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			if (parent == null)
			{
				return;
			}

			if (bloodTex != null)
			{
				Sprite2D boom = MakePixelSprite(bloodTex, center, 132, BloodExplosionFrames[0]);
				boom.Scale = new Vector2(2.8f, 2.8f);
				parent.AddChild(boom);
				PlayFrameSequence(boom, BloodExplosionFrames, 0.036, fadeTail: true);
			}
			if (atlas != null)
			{
				for (int i = 0; i < 6; i++)
				{
					float a = (Mathf.Tau / 6f) * i + EmbeddedAssetHelper.NextVisualInt(10) * 0.05f;
					Vector2 dest = center + new Vector2(Mathf.Cos(a) * 180f, Mathf.Sin(a) * 140f + 40f);
					Sprite2D drop = MakePixelSprite(atlas, center, 130, RegularTearRegion);
					drop.Scale = new Vector2(1.6f, 1.6f);
					drop.Modulate = new Color(0.95f, 0.16f, 0.18f, 0.95f);
					parent.AddChild(drop);

					Tween dt = drop.CreateTween();
					dt.TweenProperty(drop, "global_position", dest, 0.30).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
					dt.Parallel().TweenProperty(drop, "modulate:a", 0f, 0.30);
					FreeLater(dt, drop);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayHaemolacriaBurst failed: {ex.Message}");
		}
	}

	public static void PlayBoneShatterBurst(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(BoneBreakWavs, 0.65f, 1.0f, 60);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BONE_TEAR);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			for (int i = 0; i < 6; i++)
			{
				float a = (Mathf.Tau / 6f) * i + EmbeddedAssetHelper.NextVisualInt(12) * 0.04f;
				Vector2 dest = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 240f;
				Sprite2D bone = MakePixelSprite(tex, center, 131, new Rect2(0, 16, 16, 16));
				bone.Scale = new Vector2(2.4f, 2.4f);
				parent.AddChild(bone);

				Tween t = bone.CreateTween();
				t.TweenProperty(bone, "global_position", dest, 0.34).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(bone, "rotation", (i % 2 == 0 ? 1 : -1) * 5.2f, 0.34);
				t.Parallel().TweenProperty(bone, "modulate:a", 0f, 0.34);
				FreeLater(t, bone);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayBoneShatterBurst failed: {ex.Message}");
		}
	}

	public static void PlayTearSplitBurst(Creature? target, Color tint, bool detonatorSfx = false)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			if (detonatorSfx)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TEAR_DETONATOR, 0.56f, 1.0f, 65);
			}
			else
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.55f, 1.05f, 55);
			}

			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || atlas == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			int count = detonatorSfx ? 6 : 4;
			for (int i = 0; i < count; i++)
			{
				float a = (Mathf.Tau / count) * i + 0.35f;
				Vector2 dest = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 220f;
				Sprite2D tear = MakePixelSprite(atlas, center, 130, RegularTearRegion);
				tear.Scale = new Vector2(1.85f, 1.85f);
				tear.Modulate = tint;
				parent.AddChild(tear);

				Tween t = tear.CreateTween();
				t.TweenProperty(tear, "global_position", dest, 0.28);
				t.Parallel().TweenProperty(tear, "modulate:a", 0f, 0.28);
				FreeLater(t, tear);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTearSplitBurst failed: {ex.Message}");
		}
	}

	public static void PlayTwistedPairTwinShots(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.50f, 1.08f, 55);
			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || atlas == null)
			{
				return;
			}

			BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, "TwistedPairL", 1.50f, new Color(1.0f, 0.55f, 0.55f, 1.0f), 0.24f);
			BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, "TwistedPairR", 1.50f, new Color(1.0f, 0.55f, 0.55f, 1.0f), 0.24f);

			Vector2 fallbackOrigin = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
			Vector2 leftOrigin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, "TwistedPairL") ?? (fallbackOrigin + new Vector2(18f, -34f));
			Vector2 rightOrigin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, "TwistedPairR") ?? (fallbackOrigin + new Vector2(18f, 34f));
			Vector2[] origins = { leftOrigin, rightOrigin };
			foreach (Vector2 shotOrigin in origins)
			{
				Sprite2D tear = MakePixelSprite(atlas, shotOrigin, 131, RegularTearRegion);
				tear.Scale = new Vector2(1.9f, 1.9f);
				tear.Modulate = new Color(1.0f, 0.22f, 0.22f, 0.96f);
				parent.AddChild(tear);

				Tween t = tear.CreateTween();
				t.TweenProperty(tear, "global_position", dest, 0.22).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				t.TweenCallback(Callable.From(() =>
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(dest, new Color(1f, 0.35f, 0.35f, 0.85f), 0.95f);
					if (GodotObject.IsInstanceValid(tear))
					{
						tear.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTwistedPairTwinShots failed: {ex.Message}");
		}
	}

	public static void PlayFamiliarTearShot(
		Creature? actor,
		Creature? target,
		string familiarNodeName,
		Color tint,
		float scale = 2.0f,
		bool playSfx = true,
		float arcHeight = 0f,
		Vector2 scatterOffset = default)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			if (playSfx)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.50f, 0.96f + (EmbeddedAssetHelper.NextVisualInt(5) - 2) * 0.03f, 55);
			}
			BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.38f, new Color(1f, 0.88f, 0.88f, 1f), 0.24f);

			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || atlas == null)
			{
				return;
			}

			Vector2 fallbackOrigin = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 origin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
				?? (fallbackOrigin + new Vector2(20f, -24f));
			Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f)) + scatterOffset;

			Sprite2D tear = MakePixelSprite(atlas, origin, 132, RegularTearRegion);
			tear.Scale = new Vector2(scale, scale);
			tear.Modulate = tint;
			parent.AddChild(tear);

			Tween t = tear.CreateTween();
			if (Math.Abs(arcHeight) > 4f)
			{
				Vector2 mid = origin.Lerp(dest, 0.5f) + new Vector2(0f, -arcHeight);
				t.TweenProperty(tear, "global_position", mid, 0.11).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				t.TweenProperty(tear, "global_position", dest, 0.11).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			}
			else
			{
				t.TweenProperty(tear, "global_position", dest, 0.20).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			}
			t.TweenCallback(Callable.From(() =>
			{
				RelicPresentationHelper.PlayPoofSmallAtPosition(dest, new Color(tint.R, tint.G, tint.B, 0.85f), 0.95f);
				if (GodotObject.IsInstanceValid(tear))
				{
					tear.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFamiliarTearShot failed: {ex.Message}");
		}
	}

	public static void PlayFamiliarAttackByStyle(
		Creature? actor,
		Creature? target,
		string familiarNodeName,
		FamiliarVfxStyle style,
		Color tint,
		int shotIndex = 0,
		int totalShots = 1)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		bool playSfx = shotIndex == 0;
		try
		{
			switch (style)
			{
				case FamiliarVfxStyle.TechLaser:
					PlayFamiliarOriginBeam(actor, target, familiarNodeName, new Color(1.0f, 0.28f, 0.24f, 0.96f), thickness: 0.36f, isTech: true, playSfx: playSfx);
					return;

				case FamiliarVfxStyle.BrimstoneBeam:
					PlayFamiliarOriginBeam(actor, target, familiarNodeName, tint, thickness: 0.62f, isTech: false, playSfx: playSfx);
					return;

				case FamiliarVfxStyle.DarkBrimstoneRing:
				{
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.45f, new Color(0.25f, 0.12f, 0.30f, 1f), 0.32f);
					Vector2 fallbackOrigin = GetCreatureCenter(actor, new Vector2(460f, 520f));
					Vector2 famOrigin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
						?? (fallbackOrigin + new Vector2(24f, -24f));
					PlayBlackBrimstoneRingAt(famOrigin, baseRadius: 105f, maxScale: 2.55f, thicknessScale: 1.85f, holdSec: 0.22f, shake: false);
					return;
				}

				case FamiliarVfxStyle.IceTear:
					PlayFamiliarCustomTear(actor, target, familiarNodeName, "vfx_isaac_ice_tear.png", new Rect2(0, 0, 32, 32), tint, 1.85f, playSfx, AudioClipIds.SFX_FREEZE);
					PlayIceFreezeShatter(target);
					return;

				case FamiliarVfxStyle.PoisonSpit:
					PlayFamiliarCustomTear(actor, target, familiarNodeName, "vfx_isaac_booger_tear.png", new Rect2(0, 0, 32, 32), tint, 1.85f, playSfx, AudioClipIds.SFX_POISON_HURT);
					PlayStatusTearHit(target, StatusTearKind.Poison);
					return;

				case FamiliarVfxStyle.FartCloud:
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.45f, new Color(0.75f, 1f, 0.65f, 1f), 0.30f);
					PlayJupiterFartRing(actor);
					RelicPresentationHelper.PlayPoofSmallAtPosition(GetCreatureCenter(target, new Vector2(1280f, 520f)), new Color(0.62f, 0.90f, 0.42f, 0.82f), 1.55f);
					return;

				case FamiliarVfxStyle.BombBlast:
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PlayFamiliarLunge(actor?.Player, familiarNodeName, GetCreatureCenter(target, new Vector2(1280f, 520f)), 0.26f);
					RelicPresentationHelper.PlayExplosionVfx(target, 1.75f);
					return;

				case FamiliarVfxStyle.MeleeLunge:
				{
					Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PlayFamiliarLunge(actor?.Player, familiarNodeName, dest, 0.26f);
					PlayBloodSplash(target);
					if (playSfx)
					{
						RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.50f, 1.05f, 55);
					}
					return;
				}

				case FamiliarVfxStyle.HolySmite:
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.42f, new Color(1f, 0.96f, 0.72f, 1f), 0.26f);
					PlayGodheadAuraBurst(target);
					return;

				case FamiliarVfxStyle.VoidRift:
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.40f, new Color(0.78f, 0.55f, 1f, 1f), 0.28f);
					PlayOcularRiftVortex(target);
					return;

				case FamiliarVfxStyle.CoinBurst:
					BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.40f, new Color(1f, 0.92f, 0.50f, 1f), 0.26f);
					PlayCoinShower(target, 4, goldTurnSfx: false);
					return;

				case FamiliarVfxStyle.MultiTearVolley:
				{
					float spread = totalShots > 1 ? (shotIndex - (totalShots - 1) * 0.5f) : 0f;
					float arc = 36f + Math.Abs(spread) * 26f;
					Vector2 offset = new Vector2(spread * 16f, spread * 14f);
					PlayFamiliarTearShot(actor, target, familiarNodeName, tint, scale: 1.78f, playSfx: playSfx, arcHeight: arc, scatterOffset: offset);
					return;
				}

				case FamiliarVfxStyle.AuraPulse:
					PlayFamiliarAuraPulse(actor, familiarNodeName, new Color(tint.R, tint.G, tint.B, 0.70f), maxScale: 2.3f, duration: 0.38f, AudioClipIds.SFX_BLOOD_FIRE, 0.46f);
					RelicPresentationHelper.PlayPoofSmallAtPosition(GetCreatureCenter(target, new Vector2(1280f, 520f)), new Color(tint.R, tint.G, tint.B, 0.80f), 1.0f);
					return;

				default:
					PlayFamiliarTearShot(actor, target, familiarNodeName, tint, scale: 1.90f, playSfx: playSfx);
					return;
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFamiliarAttackByStyle({style}) failed: {ex.Message}");
		}
	}

	private static void PlayFamiliarCustomTear(
		Creature? actor,
		Creature target,
		string familiarNodeName,
		string texFile,
		Rect2 region,
		Color tint,
		float scale,
		bool playSfx,
		string sfxKey)
	{
		if (playSfx)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(sfxKey, 0.52f, 1.02f, 60);
		}
		BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.38f, tint, 0.24f);
		Node? parent = GetCombatVfxParent();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(texFile);
		if (parent == null || tex == null)
		{
			PlayFamiliarTearShot(actor, target, familiarNodeName, tint, scale, playSfx: false);
			return;
		}
		Vector2 fallbackOrigin = GetCreatureCenter(actor, new Vector2(460f, 520f));
		Vector2 origin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
			?? (fallbackOrigin + new Vector2(20f, -24f));
		Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
		bool useRegion = tex.GetWidth() >= region.End.X && tex.GetHeight() >= region.End.Y;
		Sprite2D spr = useRegion ? MakePixelSprite(tex, origin, 132, region) : MakePixelSprite(tex, origin, 132);
		float norm = (32f * scale) / Math.Max(1f, useRegion ? region.Size.X : tex.GetWidth());
		spr.Scale = Vector2.One * norm;
		spr.Modulate = tint;
		parent.AddChild(spr);

		Tween t = spr.CreateTween();
		t.TweenProperty(spr, "global_position", dest, 0.20).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
		t.Parallel().TweenProperty(spr, "rotation", 2.4f, 0.20);
		t.TweenCallback(Callable.From(() =>
		{
			RelicPresentationHelper.PlayPoofSmallAtPosition(dest, new Color(tint.R, tint.G, tint.B, 0.85f), 1.0f);
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.QueueFree();
			}
		}));
	}

	private static void PlayFamiliarOriginBeam(Creature? actor, Creature target, string familiarNodeName, Color tint, float thickness, bool isTech, bool playSfx)
	{
		BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.44f, tint, 0.30f);

		Vector2 fallbackOrigin = GetCreatureCenter(actor, new Vector2(460f, 520f));
		Vector2 origin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
			?? (fallbackOrigin + new Vector2(24f, -24f));

		if (!isTech)
		{
			// Familiar Brimstone beam uses the same Repentance tiled boiling blood-laser as BrimstoneCard
			float beamScale = Mathf.Clamp(thickness * 3.2f, 1.65f, 2.65f);
			BrimstoneLaserVfx.FireBeamFromOrigin(
				origin,
				new[] { target },
				pixelScale: beamScale,
				holdMs: 210,
				tint: tint,
				playSfx: playSfx,
				sfxVolume: 0.58f,
				extendToViewport: false,
				shake: false);
			return;
		}

		if (playSfx)
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(new[] { "sfx_tech_shot.wav", "sfx_tech_shot_strong.wav" }, 0.54f, 1.04f, 45);
		}

		Node? parent = GetCombatVfxParent();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_laser.png")
			?? EmbeddedAssetHelper.LoadTexture("vfx_technology_tear.png");
		if (parent == null || tex == null)
		{
			return;
		}
		Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
		Vector2 dir = dest - origin;
		float dist = Math.Max(dir.Length() + 60f, 160f);

		Sprite2D beam = MakePixelSprite(tex, origin + dir.Normalized() * (dist * 0.5f), 132, BrimstoneLaserVfx.LaserBodyFrames[0]);
		beam.Rotation = dir.Angle() - Mathf.Pi * 0.5f;
		beam.Scale = new Vector2(thickness * 1.3f, dist / 64f);
		beam.Modulate = new Color(tint.R, tint.G, tint.B, 0.96f);
		parent.AddChild(beam);

		Tween t = beam.CreateTween();
		t.TweenProperty(beam, "scale:x", thickness * 2.1f, 0.05).SetEase(Tween.EaseType.Out);
		t.TweenProperty(beam, "scale:x", 0.06f, 0.22).SetEase(Tween.EaseType.In);
		t.Parallel().TweenProperty(beam, "modulate:a", 0f, 0.22);
		FreeLater(t, beam);

		RelicPresentationHelper.PlayPoofSmallAtPosition(dest, new Color(tint.R, tint.G, tint.B, 0.92f), 1.25f);
	}

	public static void PlayFamiliarAuraPulse(
		Creature? actor,
		string familiarNodeName,
		Color tint,
		float maxScale = 2.6f,
		float duration = 0.42f,
		string? sfxKey = null,
		float sfxVol = 0.50f)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			if (!string.IsNullOrEmpty(sfxKey))
			{
				RelicPresentationHelper.PlayEmbeddedSfx(sfxKey, sfxVol, 1.0f, 60);
			}
			BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.42f, new Color(1f, 1f, 1f, 1f), Math.Min(0.32f, duration));

			Node? parent = GetCombatVfxParent();
			Texture2D? haloTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_CENSER_HALO);
			if (parent == null || haloTex == null)
			{
				return;
			}

			Vector2 origin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
				?? GetCreatureCenter(actor, new Vector2(460f, 520f));

			// Normalize 224x224 censer halo texture so maxScale=2.5 expands to ~180px instead of a 760px screen-covering blob
			float haloNorm = 72f / Math.Max(1, haloTex.GetWidth());
			Sprite2D halo = MakePixelSprite(haloTex, origin, 126);
			halo.Scale = Vector2.One * (0.45f * haloNorm);
			halo.Modulate = tint;
			parent.AddChild(halo);

			Tween t = halo.CreateTween();
			t.TweenProperty(halo, "scale", Vector2.One * (maxScale * haloNorm), duration).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			t.Parallel().TweenProperty(halo, "rotation", 1.2f, duration);
			t.Parallel().TweenProperty(halo, "modulate:a", 0f, duration).SetEase(Tween.EaseType.In);
			FreeLater(t, halo);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFamiliarAuraPulse failed: {ex.Message}");
		}
	}

	public static void PlayFamiliarDaggerSlash(Creature? actor, string familiarNodeName)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(ScytheSwipeWavs, 0.50f, 1.15f);
			BindingOfTheSpire.UI.CharacterCostumeOverlay.PulseFamiliar(actor?.Player, familiarNodeName, 1.60f, new Color(1f, 0.45f, 0.45f, 1f), 0.28f);

			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FAMILIAR_SACRIFICIAL_DAGGER);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 origin = BindingOfTheSpire.UI.CharacterCostumeOverlay.GetFamiliarGlobalPosition(actor?.Player, familiarNodeName)
				?? GetCreatureCenter(actor, new Vector2(460f, 520f));

			Sprite2D slash = MakePixelSprite(tex, origin, 129, new Rect2(0, 0, 32, 32));
			slash.Scale = Vector2.One * 2.8f;
			slash.Modulate = new Color(1f, 0.35f, 0.35f, 0.90f);
			parent.AddChild(slash);

			Tween t = slash.CreateTween();
			t.TweenProperty(slash, "rotation", Mathf.Tau, 0.34).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			t.Parallel().TweenProperty(slash, "scale", Vector2.One * 4.0f, 0.34).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(slash, "modulate:a", 0f, 0.34).SetEase(Tween.EaseType.In);
			FreeLater(t, slash);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFamiliarDaggerSlash failed: {ex.Message}");
		}
	}

	public static void PlayGeminiStrike(Creature? actor, Creature? target, bool doubleStrike)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.50f, doubleStrike ? 1.15f : 1.0f);
			PlayBloodSplash(target);
			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || atlas == null)
			{
				return;
			}

			Vector2 origin = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
			int shots = doubleStrike ? 2 : 1;
			for (int i = 0; i < shots; i++)
			{
				Sprite2D shot = MakePixelSprite(atlas, origin + new Vector2(12f, i == 0 ? -18f : 18f), 130, RegularTearRegion);
				shot.Scale = new Vector2(2.1f, 2.1f);
				shot.Modulate = doubleStrike ? new Color(1f, 0.25f, 0.35f, 0.96f) : new Color(0.95f, 0.45f, 0.50f, 0.95f);
				parent.AddChild(shot);

				Tween t = shot.CreateTween();
				if (i > 0)
				{
					t.TweenInterval(0.08);
				}
				t.TweenProperty(shot, "global_position", dest, 0.20).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				t.TweenCallback(Callable.From(() =>
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(dest, new Color(1f, 0.35f, 0.45f, 0.85f), 1.0f);
					if (GodotObject.IsInstanceValid(shot))
					{
						shot.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayGeminiStrike failed: {ex.Message}");
		}
	}

	public static async Task PlayBobsRottenHeadThrowAsync(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? headTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOBS_HEAD);
			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));

			if (parent != null && headTex != null)
			{
				Sprite2D head = MakePixelSprite(headTex, start, 134);
				head.Scale = new Vector2(2.6f, 2.6f);
				parent.AddChild(head);

				Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -180f);
				Tween t = head.CreateTween();
				t.TweenProperty(head, "global_position", mid, 0.16).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(head, "rotation", 3.1f, 0.16);
				t.TweenProperty(head, "global_position", end, 0.16).SetEase(Tween.EaseType.In);
				t.Parallel().TweenProperty(head, "rotation", 6.2f, 0.16);
				FreeLater(t, head);

				await Cmd.Wait(0.30f, ignoreCombatEnd: true);
			}

			RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.78f, 0.96f, 40);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.60f, 1.0f, 60);
			RelicPresentationHelper.PlayExplosionVfx(target, 2.8f);
			RelicPresentationHelper.PlayFartCloudVfx(target, new Color(0.45f, 0.95f, 0.35f, 0.92f), 2.5f);
			NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayBobsRottenHeadThrowAsync failed: {ex.Message}");
		}
	}

	public static void PlayIpecacLob(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(IpecacFireWavs, 0.62f, 0.92f + (EmbeddedAssetHelper.NextVisualInt(9) - 4) * 0.02f, 60);
			Node? parent = GetCombatVfxParent();
			Texture2D? atlas = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || atlas == null)
			{
				return;
			}

			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
			Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -150f);

			Sprite2D glob = MakePixelSprite(atlas, start, 132, RegularTearRegion);
			glob.Scale = new Vector2(2.6f, 2.6f);
			glob.Modulate = new Color(0.48f, 0.98f, 0.25f, 1.0f);
			parent.AddChild(glob);

			Tween t = glob.CreateTween();
			t.TweenProperty(glob, "global_position", mid, 0.14).SetEase(Tween.EaseType.Out);
			t.TweenProperty(glob, "global_position", end, 0.14).SetEase(Tween.EaseType.In);
			t.TweenCallback(Callable.From(() =>
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.60f, 1.08f, 60);
				RelicPresentationHelper.PlayFartCloudVfx(target, new Color(0.48f, 0.95f, 0.30f, 0.92f), 2.1f);
				if (GodotObject.IsInstanceValid(glob))
				{
					glob.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayIpecacLob failed: {ex.Message}");
		}
	}

	public static void PlayDrFetusBombThrow(Creature? actor, Creature? target, BombVisualHelper.BombModifiers mods = default)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(
				mods.Rocket ? AudioClipIds.SFX_ROCKET_LAUNCH : AudioClipIds.RELIC_BOMB_FUSE,
				0.58f,
				mods.Fast ? 1.22f : 1.0f,
				60);
			Node? parent = GetCombatVfxParent();
			float blastScale = mods.MrMega ? 3.5f : 2.8f;
			if (parent == null)
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.72f);
				RelicPresentationHelper.PlayExplosionVfx(target, blastScale);
				return;
			}

			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
			BombVisualHelper.ResolvedBombAppearance app = BombVisualHelper.ResolveAppearance(mods);
			float baseScale = BombVisualHelper.GetDefaultScaleForTier(app.SizeTier) * 0.93f;
			Node2D bomb = BombVisualHelper.CreateBombVisualNode(mods, start, 133);
			bomb.Scale = new Vector2(baseScale, baseScale);
			parent.AddChild(bomb);

			Tween t = bomb.CreateTween();
			if (app.Variant == BombVisualHelper.BombVariant.Rocket)
			{
				bomb.Rotation = (end - start).Angle();
				t.TweenProperty(bomb, "global_position", end, 0.22).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
			}
			else
			{
				Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -155f);
				float halfDur = mods.Fast ? 0.11f : 0.14f;
				t.TweenProperty(bomb, "global_position", mid, halfDur).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(bomb, "rotation", 2.2f, halfDur);
				t.TweenProperty(bomb, "global_position", end, halfDur).SetEase(Tween.EaseType.In);
				t.Parallel().TweenProperty(bomb, "rotation", 4.4f, halfDur);
			}
			t.TweenCallback(Callable.From(() =>
			{
				if (mods.Rocket)
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_EXPLODE, 0.78f, 1.0f, 50);
				}
				else
				{
					RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.75f, 1.0f, 50);
				}
				if (mods.Hot)
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.65f, 1.0f, 40);
				}
				RelicPresentationHelper.PlayExplosionVfx(target, blastScale);
				NGame.Instance?.ScreenShake(mods.MrMega ? ShakeStrength.Medium : ShakeStrength.Weak, ShakeDuration.Short);
				if (GodotObject.IsInstanceValid(bomb))
				{
					bomb.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayDrFetusBombThrow failed: {ex.Message}");
		}
	}

	public static void PlayFlameJet(Creature? actor, Creature? target, bool blueSoulFlame)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(blueSoulFlame ? AudioClipIds.SFX_FIRE_RUSH : AudioClipIds.SFX_FLAME_BURST, 0.60f, 1.0f, 65);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(blueSoulFlame ? AudioClipIds.VFX_ISAAC_BLUE_FLAME : AudioClipIds.VFX_ISAAC_FIRE_JET);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 pos = GetCreatureCenter(target, new Vector2(1280f, 520f));
			Rect2[] frames = blueSoulFlame ? BlueFlameFrames : FireJetFrames;
			Sprite2D fire = MakePixelSprite(tex, pos, 133, frames[0]);
			fire.Scale = blueSoulFlame ? new Vector2(3.4f, 3.4f) : new Vector2(2.8f, 2.6f);
			parent.AddChild(fire);
			PlayFrameSequence(fire, frames, 0.045, fadeTail: true);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFlameJet failed: {ex.Message}");
		}
	}

	public static void PlayAbyssLocustSwarm(Creature? actor, Creature? target, int count)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ABYSS_USE, 0.56f, 1.05f, 65);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_ABYSS_LOCUST);
			if (parent == null || tex == null)
			{
				return;
			}

			int n = Math.Clamp(count, 1, 8);
			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));

			for (int i = 0; i < n; i++)
			{
				float oy = (i - (n - 1) * 0.5f) * 26f;
				Sprite2D locust = MakePixelSprite(tex, start + new Vector2(0f, oy), 131, AbyssLocustFrames[0]);
				locust.Scale = new Vector2(2.1f, 2.1f);
				locust.Modulate = new Color(1.0f, 0.25f, 0.22f, 0.96f);
				parent.AddChild(locust);

				Tween wing = locust.CreateTween();
				wing.SetLoops(6);
				wing.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(locust))
					{
						locust.RegionRect = AbyssLocustFrames[1];
					}
				}));
				wing.TweenInterval(0.04);
				wing.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(locust))
					{
						locust.RegionRect = AbyssLocustFrames[0];
					}
				}));
				wing.TweenInterval(0.04);

				Tween move = locust.CreateTween();
				move.TweenInterval(i * 0.035);
				move.TweenProperty(locust, "global_position", end + new Vector2(0f, oy * 0.3f), 0.26).SetEase(Tween.EaseType.In);
				move.TweenCallback(Callable.From(() =>
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(end, new Color(0.95f, 0.22f, 0.20f, 0.8f), 0.9f);
					if (GodotObject.IsInstanceValid(locust))
					{
						locust.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayAbyssLocustSwarm failed: {ex.Message}");
		}
	}

	public static void PlayIceFreezeShatter(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FREEZE_SHATTER, 0.62f, 1.0f, 70);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_ICE_TEAR);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			for (int i = 0; i < 6; i++)
			{
				float a = (Mathf.Tau / 6f) * i;
				Vector2 dest = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 180f;
				Sprite2D shard = MakePixelSprite(tex, center, 132, new Rect2(0, 0, 32, 32));
				shard.Scale = new Vector2(2.0f, 2.0f);
				shard.Modulate = new Color(0.75f, 0.95f, 1.0f, 0.95f);
				parent.AddChild(shard);

				Tween t = shard.CreateTween();
				t.TweenProperty(shard, "global_position", dest, 0.30).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(shard, "rotation", 2.4f, 0.30);
				t.Parallel().TweenProperty(shard, "modulate:a", 0f, 0.30);
				FreeLater(t, shard);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayIceFreezeShatter failed: {ex.Message}");
		}
	}

	public static void PlayMarsDashImpact(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_WAR_DASH, 0.66f, 1.0f, 80);
			PlayFlameJet(actor, target, blueSoulFlame: false);
			NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayMarsDashImpact failed: {ex.Message}");
		}
	}

	public static void PlayJupiterFartRing(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayShortFartSfx(0.36f, 0.96f);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_FART_RING);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Sprite2D ring = MakePixelSprite(tex, center, 130);
			ring.Scale = new Vector2(1.0f, 1.0f);
			ring.Modulate = new Color(0.56f, 0.95f, 0.42f, 0.88f);
			parent.AddChild(ring);

			Tween t = ring.CreateTween();
			t.TweenProperty(ring, "scale", new Vector2(5.4f, 4.2f), 0.42).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.42);
			FreeLater(t, ring);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayJupiterFartRing failed: {ex.Message}");
		}
	}

	public static void PlaySaturnusOrbitBarrage(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx("sfx_godhead_tears.wav", 0.56f, 1.12f, 70);
			Node? parent = GetCombatVfxParent();
			Texture2D? haloTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SATURNUS_HALO);
			if (parent == null || haloTex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Sprite2D halo = MakePixelSprite(haloTex, center, 130);
			halo.Scale = new Vector2(1.4f, 1.4f);
			halo.Modulate = new Color(0.85f, 0.92f, 1.0f, 0.92f);
			parent.AddChild(halo);

			Tween t = halo.CreateTween();
			t.TweenProperty(halo, "scale", new Vector2(4.4f, 4.4f), 0.40).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(halo, "rotation", 3.2f, 0.40);
			t.Parallel().TweenProperty(halo, "modulate:a", 0f, 0.40);
			FreeLater(t, halo);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySaturnusOrbitBarrage failed: {ex.Message}");
		}
	}

	public static void PlaySpearOfDestinyThrust(Creature? actor, Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(AngelBlastWavs, 0.55f, 1.18f, 65);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SPEAR_OF_DESTINY);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 start = GetCreatureCenter(actor, new Vector2(460f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
			float angle = (end - start).Angle();

			Sprite2D spear = MakePixelSprite(tex, start, 133, new Rect2(0, 0, 64, 32));
			spear.Rotation = angle;
			spear.Scale = new Vector2(2.8f, 2.8f);
			parent.AddChild(spear);

			Tween t = spear.CreateTween();
			t.TweenProperty(spear, "global_position", end, 0.16).SetEase(Tween.EaseType.In);
			t.TweenProperty(spear, "modulate:a", 0f, 0.18);
			FreeLater(t, spear);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySpearOfDestinyThrust failed: {ex.Message}");
		}
	}

	public static void PlayPentagramRitual(Creature? actor)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.62f, 1.0f, 90);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_PENTAGRAM);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 pos = GetCreatureFeet(actor, new Vector2(460f, 660f));
			Sprite2D p = MakePixelSprite(tex, pos, 121, PentagramFrames[0]);
			p.Scale = new Vector2(3.6f, 2.1f);
			p.Modulate = new Color(1.0f, 0.25f, 0.25f, 0.94f);
			parent.AddChild(p);
			PlayFrameSequence(p, PentagramFrames, 0.045, fadeTail: true, new Color(1.0f, 0.25f, 0.25f, 0.94f));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayPentagramRitual failed: {ex.Message}");
		}
	}

	public static void PlayCoinShower(Creature? target, int count, bool goldTurnSfx = false)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(goldTurnSfx ? AudioClipIds.SFX_GOLD_TURN : AudioClipIds.SFX_COINS_FALLING, 0.62f, 1.0f, 70);
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_COIN_TEAR);
			if (parent == null || tex == null)
			{
				return;
			}

			Vector2 center = GetCreatureCenter(target, new Vector2(640f, 520f));
			int n = Math.Clamp(count, 2, 10);
			for (int i = 0; i < n; i++)
			{
				float dx = (EmbeddedAssetHelper.NextVisualInt(160) - 80);
				float dy = -90f - EmbeddedAssetHelper.NextVisualInt(90);
				Sprite2D coin = MakePixelSprite(tex, center, 134, CoinTearFrames[i % CoinTearFrames.Length]);
				coin.Scale = new Vector2(2.0f, 2.0f);
				parent.AddChild(coin);

				Tween t = coin.CreateTween();
				t.TweenProperty(coin, "global_position", center + new Vector2(dx, dy), 0.24).SetEase(Tween.EaseType.Out);
				t.TweenProperty(coin, "global_position", center + new Vector2(dx * 1.3f, 80f), 0.28).SetEase(Tween.EaseType.In);
				t.Parallel().TweenProperty(coin, "modulate:a", 0f, 0.28);
				FreeLater(t, coin);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayCoinShower failed: {ex.Message}");
		}
	}

	public static void PlayStatusTearHit(Creature? target, StatusTearKind kind)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 pos = GetCreatureCenter(target, new Vector2(1280f, 520f));
			switch (kind)
			{
				case StatusTearKind.Booger:
				{
					RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.55f, 0.85f, 60);
					Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOOGER_TEAR);
					if (parent == null || tex == null) return;
					Sprite2D s = MakePixelSprite(tex, pos, 131, new Rect2(0, 16, 16, 16));
					s.Scale = new Vector2(2.8f, 2.8f);
					parent.AddChild(s);
					Tween t = s.CreateTween();
					t.TweenProperty(s, "scale", new Vector2(4.2f, 4.2f), 0.22);
					t.Parallel().TweenProperty(s, "modulate:a", 0f, 0.22);
					FreeLater(t, s);
					break;
				}
				case StatusTearKind.Egg:
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_SPIDER_COUGH, 0.55f, 1.0f, 70);
					Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_EGG_TEAR);
					if (parent == null || tex == null) return;
					Sprite2D s = MakePixelSprite(tex, pos, 131, new Rect2(0, 16, 16, 16));
					s.Scale = new Vector2(2.8f, 2.8f);
					parent.AddChild(s);
					Tween t = s.CreateTween();
					t.TweenProperty(s, "scale", new Vector2(4.2f, 4.2f), 0.22);
					t.Parallel().TweenProperty(s, "modulate:a", 0f, 0.22);
					FreeLater(t, s);
					break;
				}
				case StatusTearKind.DarkMatter:
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.45f, 1.15f, 80);
					Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_DARK_MATTER_TEAR);
					if (parent == null || tex == null) return;
					Sprite2D s = MakePixelSprite(tex, pos, 131, DarkMatterFrames[0]);
					s.Scale = new Vector2(2.4f, 2.4f);
					parent.AddChild(s);
					PlayFrameSequence(s, DarkMatterFrames, 0.055, fadeTail: true);
					break;
				}
				case StatusTearKind.Tar:
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TAR_SPIT, 0.55f, 1.0f, 70);
					Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TAR_BUBBLE);
					if (parent == null || tex == null) return;
					Sprite2D s = MakePixelSprite(tex, pos, 131, TarBubbleFrames[0]);
					s.Scale = new Vector2(3.6f, 3.6f);
					parent.AddChild(s);
					PlayFrameSequence(s, TarBubbleFrames, 0.04, fadeTail: true);
					break;
				}
				case StatusTearKind.Poison:
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.55f, 1.0f, 70);
					RelicPresentationHelper.PlayFartCloudVfx(target, new Color(0.55f, 0.96f, 0.35f, 0.88f), 1.8f);
					break;
				}
				case StatusTearKind.Web:
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_SPIDER_COUGH, 0.50f, 1.12f, 70);
					RelicPresentationHelper.PlayPoofSmallAtPosition(pos, new Color(0.92f, 0.92f, 0.96f, 0.90f), 1.6f);
					break;
				}
				case StatusTearKind.BloodSplatter:
				default:
				{
					PlayBloodSplash(target);
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayStatusTearHit({kind}) failed: {ex.Message}");
		}
	}

	public static void PlayBloodSplash(Creature? target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfxVariant(SplatterWavs, 0.58f, 0.95f, 55);
			Node? parent = GetCombatVfxParent();
			Texture2D? bloodTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BLOOD_EXPLOSION);
			if (parent == null || bloodTex == null)
			{
				return;
			}
			Vector2 center = GetCreatureCenter(target, new Vector2(460f, 520f));
			Sprite2D boom = MakePixelSprite(bloodTex, center, 132, BloodExplosionFrames[0]);
			boom.Scale = new Vector2(2.2f, 2.2f);
			parent.AddChild(boom);
			PlayFrameSequence(boom, BloodExplosionFrames, 0.036, fadeTail: true);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayBloodSplash failed: {ex.Message}");
		}
	}

	public static void PlayShieldBlockSpark(Creature? actor)
	{
		if (!CanPlay() || actor == null)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TEAR_BLOCK, 0.60f, 1.0f, 70);
			Vector2 pos = GetCreatureCenter(actor, new Vector2(460f, 520f));
			RelicPresentationHelper.PlayPoofSmallAtPosition(pos + new Vector2(40f, 0f), new Color(0.88f, 0.95f, 1.0f, 0.9f), 1.3f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayShieldBlockSpark failed: {ex.Message}");
		}
	}

	public static void PlayStairwayDescend()
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HEAVENS_LIGHT_DOOR, 0.68f, 1.0f, 140);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_LADDER, 0.62f, 1.0f, 140);
			Node? host = (Node?)NGame.Instance;
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_STAIRWAY);
			if (host == null || !GodotObject.IsInstanceValid(host) || tex == null)
			{
				return;
			}

			CanvasLayer layer = new CanvasLayer { Name = "IsaacStairwayOverlay", Layer = 115 };
			host.AddChild(layer);
			Vector2 vp = layer.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
			Sprite2D ladder = new Sprite2D
			{
				Texture = tex,
				Centered = true,
				Position = new Vector2(vp.X * 0.5f, -180f),
				Scale = new Vector2(3.6f, 3.6f),
				Modulate = new Color(1.0f, 0.98f, 0.85f, 0.96f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			layer.AddChild(ladder);

			Tween t = layer.CreateTween();
			t.TweenProperty(ladder, "position:y", vp.Y * 0.42f, 0.42).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			t.TweenInterval(0.35);
			t.TweenProperty(ladder, "modulate:a", 0f, 0.25);
			t.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(layer))
				{
					layer.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayStairwayDescend failed: {ex.Message}");
		}
	}

	// =========================================================================
	// Overhauled C Section Orbiting Fetus, Godhead Homing Halo & Weapon Card VFX
	// =========================================================================

	private sealed class OrbitingFetusState
	{
		public Node2D? Root;
		public readonly List<Sprite2D> Sprites = new();
		public float Phase;
		public float AnimAccum;
		public int FrameIdx;
		public float LungeTimer;
		public Action? TickAction;
		public SceneTree? Tree;
	}

	private static readonly ConditionalWeakTable<Creature, OrbitingFetusState> OrbitingFetuses = new();

	public static async Task PlayCSectionFetusLaunchAsync(Creature? actor, Creature target, int shotCount)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture("vfx_c_section_fetus.png");
			if (parent == null || tex == null)
			{
				return;
			}
			int count = Math.Clamp(shotCount, 1, 5);
			Vector2 start = GetCreatureCenter(actor, new Vector2(420f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
			int fw = Math.Min(24, tex.GetWidth());
			int fh = tex.GetHeight();
			int fcount = Math.Max(1, tex.GetWidth() / fw);

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.56f, 1.02f, 50);

			for (int i = 0; i < count; i++)
			{
				float spreadY = (i - (count - 1) * 0.5f) * 75f;
				Vector2 mid = (start + end) * 0.5f + new Vector2(-40f, -110f + spreadY);
				Sprite2D fetus = MakePixelSprite(tex, start + new Vector2(0f, spreadY * 0.25f), 134, new Rect2(0, 0, fw, fh));
				fetus.Scale = new Vector2(2.6f, 2.6f);
				parent.AddChild(fetus);

				Tween anim = fetus.CreateTween();
				for (int f = 0; f < 8; f++)
				{
					int idx = (f + i) % fcount;
					anim.TweenCallback(Callable.From(() =>
					{
						if (GodotObject.IsInstanceValid(fetus))
						{
							fetus.RegionRect = new Rect2(idx * fw, 0, fw, fh);
						}
					}));
					anim.TweenInterval(0.055);
				}

				Tween t = fetus.CreateTween();
				t.TweenProperty(fetus, "global_position", mid, 0.16).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(fetus, "rotation", 0.28f, 0.16);
				t.TweenProperty(fetus, "global_position", end + new Vector2(spreadY * 0.2f, spreadY * 0.15f), 0.18).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
				t.Parallel().TweenProperty(fetus, "rotation", -0.18f, 0.18);
				t.TweenCallback(Callable.From(() =>
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(end, new Color(1.0f, 0.65f, 0.68f, 0.92f), 1.3f);
					if (GodotObject.IsInstanceValid(fetus))
					{
						fetus.QueueFree();
					}
				}));
			}

			await Task.Delay(320);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayCSectionFetusLaunchAsync failed: {ex.Message}");
		}
	}

	public static void AttachOrbitingFetusVisual(Creature target, int fetusCount = 1)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			DetachOrbitingFetusVisual(target);
			NCombatRoom? room = NCombatRoom.Instance;
			NCreature? node = room?.GetCreatureNode(target);
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture("vfx_c_section_fetus.png");
			if (node == null || !GodotObject.IsInstanceValid(node) || tex == null)
			{
				return;
			}

			int fw = Math.Min(24, tex.GetWidth());
			int fh = tex.GetHeight();
			int fcount = Math.Max(1, tex.GetWidth() / fw);
			int clampedCount = Math.Clamp(fetusCount, 1, 5);

			Node2D root = new Node2D
			{
				Name = "IsaacCSectionOrbiters",
				Position = new Vector2(0f, -85f),
				ZIndex = 20
			};
			node.AddChild(root);

			OrbitingFetusState state = new() { Root = root, Tree = node.GetTree() };
			for (int i = 0; i < clampedCount; i++)
			{
				Sprite2D sp = new Sprite2D
				{
					Texture = tex,
					RegionEnabled = true,
					RegionRect = new Rect2(0, 0, fw, fh),
					Centered = true,
					Scale = new Vector2(2.4f, 2.4f),
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				root.AddChild(sp);
				state.Sprites.Add(sp);
			}

			if (state.Tree != null)
			{
				state.TickAction = () =>
				{
					if (state.Root == null || !GodotObject.IsInstanceValid(state.Root))
					{
						if (state.Tree != null && state.TickAction != null)
						{
							try { state.Tree.ProcessFrame -= state.TickAction; } catch { }
						}
						return;
					}
					state.Phase += 0.055f;
					state.AnimAccum += 0.016f;
					if (state.LungeTimer > 0f)
					{
						state.LungeTimer = Math.Max(0f, state.LungeTimer - 0.016f);
					}
					if (state.AnimAccum >= 0.085f)
					{
						state.AnimAccum = 0f;
						state.FrameIdx = (state.FrameIdx + 1) % fcount;
					}
					float lunge = state.LungeTimer > 0f ? Mathf.Sin(state.LungeTimer * Mathf.Pi / 0.28f) : 0f;
					float rx = 74f * (1f - 0.65f * lunge);
					float ry = 28f * (1f - 0.55f * lunge);
					for (int i = 0; i < state.Sprites.Count; i++)
					{
						Sprite2D sp = state.Sprites[i];
						if (!GodotObject.IsInstanceValid(sp))
						{
							continue;
						}
						float ang = state.Phase + (i * Mathf.Tau / state.Sprites.Count);
						float x = Mathf.Cos(ang) * rx;
						float y = Mathf.Sin(ang) * ry;
						float depthScale = 2.15f + 0.55f * Mathf.Sin(ang) + 0.65f * lunge;
						sp.Position = new Vector2(x, y);
						sp.Scale = new Vector2(depthScale * (Mathf.Sin(ang) >= 0f ? 1f : -1f), depthScale);
						sp.ZIndex = Mathf.Sin(ang) >= 0f ? 25 : -5;
						sp.RegionRect = new Rect2(((state.FrameIdx + i) % fcount) * fw, 0, fw, fh);
						sp.Modulate = lunge > 0.1f ? new Color(1.3f, 0.78f, 0.78f, 1f) : Colors.White;
					}
				};
				state.Tree.ProcessFrame += state.TickAction;
			}

			OrbitingFetuses.AddOrUpdate(target, state);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] AttachOrbitingFetusVisual failed: {ex.Message}");
		}
	}

	public static void PulseOrbitingFetusAttack(Creature target)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			if (OrbitingFetuses.TryGetValue(target, out OrbitingFetusState? state))
			{
				state.LungeTimer = 0.28f;
			}
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.42f, 1.15f, 60);
			Vector2 center = GetCreatureCenter(target, new Vector2(1280f, 520f));
			RelicPresentationHelper.PlayPoofSmallAtPosition(center, new Color(1.0f, 0.35f, 0.35f, 0.9f), 1.35f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PulseOrbitingFetusAttack failed: {ex.Message}");
		}
	}

	public static void PlayCSectionFetusTransfer(Creature from, Creature to)
	{
		if (!CanPlay() || from == null || to == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture("vfx_c_section_fetus.png");
			if (parent == null || tex == null)
			{
				return;
			}
			Vector2 start = GetCreatureCenter(from, new Vector2(1180f, 520f));
			Vector2 end = GetCreatureCenter(to, new Vector2(1420f, 520f));
			int fw = Math.Min(24, tex.GetWidth());
			int fh = tex.GetHeight();
			Sprite2D sp = MakePixelSprite(tex, start, 134, new Rect2(0, 0, fw, fh));
			sp.Scale = new Vector2(2.5f, 2.5f);
			parent.AddChild(sp);

			Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -85f);
			Tween t = sp.CreateTween();
			t.TweenProperty(sp, "global_position", mid, 0.14).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			t.TweenProperty(sp, "global_position", end, 0.14).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
			FreeLater(t, sp);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayCSectionFetusTransfer failed: {ex.Message}");
		}
	}

	public static void DetachOrbitingFetusVisual(Creature target)
	{
		if (target == null)
		{
			return;
		}
		try
		{
			if (OrbitingFetuses.TryGetValue(target, out OrbitingFetusState? state))
			{
				if (state.Tree != null && state.TickAction != null)
				{
					try { state.Tree.ProcessFrame -= state.TickAction; } catch { }
				}
				if (state.Root != null && GodotObject.IsInstanceValid(state.Root))
				{
					state.Root.QueueFree();
				}
				OrbitingFetuses.Remove(target);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] DetachOrbitingFetusVisual failed: {ex.Message}");
		}
	}

	public static void PlayGodheadHomingHaloShot(Creature? actor, Creature target, IReadOnlyList<Creature> auraTargets)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? iconTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_GODHEAD_ICON);
			Texture2D? haloTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_GODHEAD_HALO)
				?? EmbeddedAssetHelper.LoadTexture("vfx_godhead_tear.png");
			if (parent == null || (iconTex == null && haloTex == null))
			{
				return;
			}

			Vector2 targetCenter = GetCreatureCenter(target, new Vector2(1280f, 520f));
			RelicPresentationHelper.PlayEmbeddedSfx("sfx_godhead_tears.wav", 0.56f, 1.0f, 60);

			// 1. Original three-eyed Godhead emblem hovering above the enemy's head
			if (iconTex != null)
			{
				Vector2 headPos = targetCenter + new Vector2(0f, -118f);
				Sprite2D eyeEmblem = MakePixelSprite(iconTex, headPos + new Vector2(0f, 18f), 137);
				eyeEmblem.Scale = new Vector2(0.4f, 0.4f);
				eyeEmblem.Modulate = new Color(1.0f, 0.98f, 0.85f, 0.0f);
				parent.AddChild(eyeEmblem);

				Tween et = eyeEmblem.CreateTween();
				et.TweenProperty(eyeEmblem, "scale", new Vector2(3.1f, 3.1f), 0.16).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
				et.Parallel().TweenProperty(eyeEmblem, "global_position:y", headPos.Y, 0.16).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				et.Parallel().TweenProperty(eyeEmblem, "modulate:a", 1.0f, 0.12);
				et.TweenInterval(0.32);
				et.TweenProperty(eyeEmblem, "global_position:y", headPos.Y - 18f, 0.22);
				et.Parallel().TweenProperty(eyeEmblem, "modulate:a", 0f, 0.22);
				FreeLater(et, eyeEmblem);
			}

			// 2. Original Isaac golden-yellow Godhead aura ring enveloping affected enemies
			if (haloTex != null)
			{
				HashSet<Creature> uniqueTargets = new HashSet<Creature> { target };
				if (auraTargets != null)
				{
					foreach (Creature e in auraTargets)
					{
						if (e != null && e.IsAlive) uniqueTargets.Add(e);
					}
				}

				foreach (Creature e in uniqueTargets)
				{
					Vector2 ep = GetCreatureCenter(e, targetCenter);
					float targetScale = e == target ? 6.2f : 5.0f;

					Sprite2D outerHalo = MakePixelSprite(haloTex, ep, 134);
					outerHalo.Scale = new Vector2(1.2f, 1.2f);
					outerHalo.Modulate = new Color(1.0f, 0.94f, 0.46f, 0.78f);
					parent.AddChild(outerHalo);

					Sprite2D innerGlow = MakePixelSprite(haloTex, ep, 135);
					innerGlow.Scale = new Vector2(0.9f, 0.9f);
					innerGlow.Modulate = new Color(1.0f, 0.99f, 0.78f, 0.55f);
					parent.AddChild(innerGlow);

					Tween ht = outerHalo.CreateTween();
					ht.TweenProperty(outerHalo, "scale", new Vector2(targetScale, targetScale), 0.18).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
					ht.TweenProperty(outerHalo, "scale", new Vector2(targetScale * 1.08f, targetScale * 1.08f), 0.24).SetTrans(Tween.TransitionType.Sine);
					ht.TweenProperty(outerHalo, "scale", new Vector2(targetScale * 1.22f, targetScale * 1.22f), 0.22);
					ht.Parallel().TweenProperty(outerHalo, "modulate:a", 0f, 0.22);
					FreeLater(ht, outerHalo);

					Tween it = innerGlow.CreateTween();
					it.TweenProperty(innerGlow, "scale", new Vector2(targetScale * 0.72f, targetScale * 0.72f), 0.18).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
					it.TweenInterval(0.22);
					it.TweenProperty(innerGlow, "modulate:a", 0f, 0.20);
					FreeLater(it, innerGlow);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayGodheadHomingHaloShot failed: {ex.Message}");
		}
	}

	public static async Task PlayIpecacCardVolleyAsync(Creature? actor, Creature target, int shotCount)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BULLET_ATLAS);
			if (parent == null || tex == null)
			{
				return;
			}
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1280f, 520f));
			int count = Math.Clamp(shotCount, 1, 4);
			RelicPresentationHelper.PlayEmbeddedSfxVariant(IpecacFireWavs, 0.64f, 0.90f + (EmbeddedAssetHelper.NextVisualInt(9) - 4) * 0.02f, 50);

			for (int i = 0; i < count; i++)
			{
				float off = (i - (count - 1) * 0.5f) * 38f;
				Vector2 apex = (start + end) * 0.5f + new Vector2(off, -210f);
				Sprite2D blob = MakePixelSprite(tex, start, 134, new Rect2(128, 0, 32, 32));
				blob.Scale = new Vector2(2.7f, 2.7f);
				blob.Modulate = new Color(0.55f, 1.0f, 0.32f, 1f);
				parent.AddChild(blob);

				Tween t = blob.CreateTween();
				t.TweenProperty(blob, "global_position", apex, 0.20).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(blob, "scale", new Vector2(3.4f, 3.4f), 0.20);
				t.TweenProperty(blob, "global_position", end + new Vector2(off * 0.4f, 0f), 0.20).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
				t.Parallel().TweenProperty(blob, "rotation", 2.2f, 0.40);
				FreeLater(t, blob);
			}
			await Task.Delay(390);
			RelicPresentationHelper.PlayExplosionVfx(target, 2.5f);
			RelicPresentationHelper.PlayFartCloudVfx(target, new Color(0.45f, 0.95f, 0.30f, 0.92f), 2.3f);
			try { NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayIpecacCardVolleyAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayDrFetusCardBombAsync(Creature? actor, IReadOnlyList<Creature> enemies, int shotCount, BombVisualHelper.BombModifiers mods = default)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f));
			Vector2 center = GetCreatureCenter(enemies[0], new Vector2(1280f, 520f));
			if (enemies.Count > 1)
			{
				Vector2 sum = Vector2.Zero;
				foreach (Creature e in enemies)
				{
					sum += GetCreatureCenter(e, center);
				}
				center = sum / enemies.Count;
			}

			BombVisualHelper.ResolvedBombAppearance app = BombVisualHelper.ResolveAppearance(mods);
			float baseScale = BombVisualHelper.GetDefaultScaleForTier(app.SizeTier) * 0.93f;
			(Color pulsePeak, _) = BombVisualHelper.GetFuseFlashColors(mods);

			RelicPresentationHelper.PlayEmbeddedSfx(
				app.Variant == BombVisualHelper.BombVariant.Rocket ? AudioClipIds.SFX_ROCKET_LAUNCH : AudioClipIds.RELIC_BOMB_FUSE,
				0.64f,
				mods.Fast ? 1.22f : 1.0f,
				50);

			if (parent != null)
			{
				int count = Math.Clamp(shotCount, 1, 3);
				for (int i = 0; i < count; i++)
				{
					float off = (i - (count - 1) * 0.5f) * 85f;
					Vector2 dest = center + new Vector2(off, 10f);
					Node2D bomb = BombVisualHelper.CreateBombVisualNode(mods, start, 134);
					bomb.Scale = new Vector2(baseScale, baseScale);
					parent.AddChild(bomb);

					Tween t = bomb.CreateTween();
					if (app.Variant == BombVisualHelper.BombVariant.Rocket)
					{
						bomb.Rotation = (dest - start).Angle();
						t.TweenProperty(bomb, "global_position", dest, 0.24).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
					}
					else
					{
						Vector2 apex = (start + dest) * 0.5f + new Vector2(0f, -180f);
						float halfDur = mods.Fast ? 0.12f : 0.16f;
						t.TweenProperty(bomb, "global_position", apex, halfDur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
						t.TweenProperty(bomb, "global_position", dest, halfDur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
						t.TweenProperty(bomb, "modulate", pulsePeak, 0.07);
						t.TweenProperty(bomb, "modulate", Colors.White, 0.07);
					}
					FreeLater(t, bomb);
				}
			}
			await Task.Delay(app.Variant == BombVisualHelper.BombVariant.Rocket ? 250 : (mods.Fast ? 340 : 440));
			if (app.Variant == BombVisualHelper.BombVariant.Rocket)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_EXPLODE, 0.80f, 1.0f, 40);
			}
			else
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.74f, mods.Glitter ? 1.28f : 1.12f, 40);
			}
			if (mods.Hot)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.68f, 1.0f, 40);
			}
			float blastScale = mods.MrMega ? 3.3f : 2.4f;
			foreach (Creature e in enemies)
			{
				RelicPresentationHelper.PlayExplosionVfx(e, blastScale);
			}
			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayDrFetusCardBombAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayTechnologyCardBeamAsync(Creature? actor, Creature target, IReadOnlyList<Creature> piercedOthers, int shotCount)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		try
		{
			Vector2 start = GetCreatureCenter(actor, new Vector2(400f, 520f));
			Vector2 end = GetCreatureCenter(target, new Vector2(1300f, 520f));
			int count = Math.Clamp(shotCount, 1, 4);

			RelicPresentationHelper.PlayEmbeddedSfxVariant(
				new[] { "sfx_tech_shot.wav", "sfx_tech_shot_strong.wav" },
				0.64f,
				1.0f + (EmbeddedAssetHelper.NextVisualInt(9) - 4) * 0.015f,
				40);

			for (int i = 0; i < count; i++)
			{
				float offY = (i - (count - 1) * 0.5f) * 24f;
				SpawnAuthenticTechBeam(
					start + new Vector2(0f, offY),
					end + new Vector2(0f, offY),
					widthScale: count > 1 ? 1.35f : 1.75f,
					new Color(1.0f, 0.94f, 0.94f, 0.98f),
					extendPastEnd: true);
			}

			PlayTechImpactSpark(end, 2.7f);
			if (piercedOthers != null)
			{
				foreach (Creature other in piercedOthers)
				{
					if (other != null && other.IsAlive)
					{
						Vector2 op = GetCreatureCenter(other, end);
						PlayTechImpactSpark(op, 2.2f);
					}
				}
			}
			await Task.Delay(180);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTechnologyCardBeamAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayTechXGlidingRingAsync(Creature? actor, IReadOnlyList<Creature> enemies, int shotCount, bool charged)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? techTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TECH_LASER);
			if (parent == null || techTex == null)
			{
				return;
			}
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f));
			float maxX = start.X + 980f;
			float sumY = 0f;
			List<Vector2> enemyPositions = new List<Vector2>(enemies.Count);
			foreach (Creature e in enemies)
			{
				Vector2 ep = GetCreatureCenter(e, new Vector2(1280f, 520f));
				enemyPositions.Add(ep);
				if (ep.X + 160f > maxX)
				{
					maxX = ep.X + 160f;
				}
				sumY += ep.Y;
			}
			float avgY = enemyPositions.Count > 0 ? sumY / enemyPositions.Count : start.Y;
			Vector2 end = new Vector2(maxX, avgY);

			RelicPresentationHelper.PlayEmbeddedSfxVariant(TechXRingWavs, 0.66f, charged ? 0.88f : 1.02f, 45);
			int count = Math.Clamp(shotCount, 1, 3);
			float ringRadius = charged ? 175f : 132f;
			float thickness = charged ? 2.15f : 1.72f;
			Color ringTint = charged ? new Color(1.0f, 0.88f, 0.88f, 0.99f) : new Color(1.0f, 0.95f, 0.95f, 0.98f);

			for (int i = 0; i < count; i++)
			{
				float offY = (i - (count - 1) * 0.5f) * 90f;
				Node2D ring = CreateRingLaserNode(
					techTex,
					TechLaserBodyFrames,
					start + new Vector2(40f, offY),
					radiusPx: ringRadius,
					thicknessScale: thickness,
					tint: ringTint,
					frameSec: 0.04,
					segmentCount: charged ? 42 : 36,
					zIndex: 135);
				ring.Scale = new Vector2(0.35f, 0.35f);
				parent.AddChild(ring);

				Tween t = ring.CreateTween();
				t.TweenProperty(ring, "scale", Vector2.One, 0.12).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(ring, "global_position", end + new Vector2(0f, offY), 0.48).SetTrans(Tween.TransitionType.Linear);
				t.TweenProperty(ring, "modulate:a", 0f, 0.12);
				FreeLater(t, ring);
			}

			await Task.Delay(210);
			foreach (Vector2 ep in enemyPositions)
			{
				PlayTechImpactSpark(ep, charged ? 2.8f : 2.3f);
			}
			await Task.Delay(170);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTechXGlidingRingAsync failed: {ex.Message}");
		}
	}

	public static async Task PlaySpiritSwordComboAsync(Creature? actor, Creature target, int shotCount, bool spinWave)
	{
		if (!CanPlay() || target == null)
		{
			return;
		}
		NCreature? playerNode = actor != null ? NCombatRoom.Instance?.GetCreatureNode(actor) : null;
		bool canMovePlayer = playerNode != null && GodotObject.IsInstanceValid(playerNode);
		Vector2 origPlayerPos = canMovePlayer ? playerNode!.GlobalPosition : Vector2.Zero;
		Node2D? heldRig = null;

		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? swordTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SPIRIT_SWORD);
			Vector2 actorCenter = GetCreatureCenter(actor, new Vector2(440f, 520f));
			Vector2 targetCenter = GetCreatureCenter(target, new Vector2(1280f, 520f));

			Vector2 meleePlayerPos = origPlayerPos;
			Vector2 meleeActorCenter = new Vector2(targetCenter.X - 145f, targetCenter.Y);
			if (canMovePlayer)
			{
				Vector2 centerOffset = actorCenter - origPlayerPos;
				meleePlayerPos = meleeActorCenter - centerOffset;
			}

			// Create handheld Spirit Sword rig attached to player's position
			Sprite2D? blade = null;
			if (parent != null && swordTex != null)
			{
				heldRig = new Node2D
				{
					Name = "IsaacHandheldSpiritSword",
					GlobalPosition = actorCenter + new Vector2(36f, -8f),
					ZIndex = 136
				};
				parent.AddChild(heldRig);

				blade = new Sprite2D
				{
					Texture = swordTex,
					RegionEnabled = true,
					RegionRect = SpiritSwordFrames[1],
					Centered = false,
					Offset = new Vector2(-10f, -16f),
					Scale = new Vector2(2.8f, 2.8f),
					Rotation = -0.85f,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				heldRig.AddChild(blade);
			}

			// Step 1: Dash player holding Spirit Sword right up to the enemy
			if (canMovePlayer)
			{
				Tween dash = playerNode!.CreateTween();
				dash.TweenProperty(playerNode, "global_position", meleePlayerPos, 0.14).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			}
			if (heldRig != null && GodotObject.IsInstanceValid(heldRig))
			{
				Tween rigDash = heldRig.CreateTween();
				rigDash.TweenProperty(heldRig, "global_position", meleeActorCenter + new Vector2(38f, -6f), 0.14).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
			}
			await Task.Delay(145);

			// Step 2: Execute 3 handheld sword slashes in melee range (downward, upward, horizontal)
			float[] startAngles = { -1.35f, 1.15f, -0.95f };
			float[] endAngles = { 1.10f, -1.25f, 0.95f };

			for (int i = 0; i < 3; i++)
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(SpiritSwordWavs, 0.70f, 0.96f + i * 0.06f, 45);

				if (canMovePlayer && GodotObject.IsInstanceValid(playerNode))
				{
					Tween lunge = playerNode!.CreateTween();
					lunge.TweenProperty(playerNode, "global_position:x", meleePlayerPos.X + 28f, 0.055).SetEase(Tween.EaseType.Out);
					lunge.TweenProperty(playerNode, "global_position:x", meleePlayerPos.X, 0.065).SetEase(Tween.EaseType.In);
				}

				if (heldRig != null && GodotObject.IsInstanceValid(heldRig) && blade != null && GodotObject.IsInstanceValid(blade))
				{
					heldRig.GlobalPosition = meleeActorCenter + new Vector2(46f, -6f);
					blade.Rotation = startAngles[i];
					blade.RegionRect = SpiritSwordFrames[Math.Min(i + 1, SpiritSwordFrames.Length - 1)];
					Tween swing = blade.CreateTween();
					swing.TweenProperty(blade, "rotation", endAngles[i], 0.095).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
				}

				if (parent != null && swordTex != null)
				{
					Sprite2D arc = MakePixelSprite(swordTex, targetCenter + new Vector2(-18f, 0f), 137, SpiritSwordArcFrames[0]);
					arc.Scale = new Vector2(2.6f, i == 1 ? -2.6f : 2.6f);
					arc.Rotation = (i - 1) * 0.28f;
					arc.Modulate = new Color(0.88f, 0.97f, 1.0f, 0.96f);
					parent.AddChild(arc);
					PlayFrameSequence(arc, SpiritSwordArcFrames, 0.028, fadeTail: true, new Color(0.88f, 0.97f, 1.0f, 0.96f));
				}

				RelicPresentationHelper.PlayPoofSmallAtPosition(targetCenter, new Color(0.85f, 0.95f, 1.0f, 0.85f), 1.1f);
				await Task.Delay(115);
			}

			// Step 3: Optional charged 360-degree spin slash around the player in melee range
			if (spinWave && parent != null && swordTex != null)
			{
				RelicPresentationHelper.PlayEmbeddedSfxVariant(SpiritSwordWavs, 0.82f, 0.85f, 35);
				if (blade != null && GodotObject.IsInstanceValid(blade))
				{
					Tween spinBlade = blade.CreateTween();
					spinBlade.TweenProperty(blade, "rotation", blade.Rotation + Mathf.Tau * 1.5f, 0.24).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
				}

				for (int q = 0; q < 2; q++)
				{
					Sprite2D spinArc = MakePixelSprite(swordTex, meleeActorCenter + new Vector2(36f, 0f), 137, SpiritSwordArcFrames[0]);
					spinArc.Scale = new Vector2(3.6f, 3.6f);
					spinArc.Rotation = q * Mathf.Pi;
					spinArc.Modulate = new Color(1.0f, 0.94f, 0.48f, 0.96f);
					parent.AddChild(spinArc);

					Tween st = spinArc.CreateTween();
					st.TweenProperty(spinArc, "rotation", q * Mathf.Pi + Mathf.Tau, 0.26).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
					PlayFrameSequence(spinArc, SpiritSwordArcFrames, 0.06, fadeTail: true, new Color(1.0f, 0.94f, 0.48f, 0.96f));
				}
				try { NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short); } catch { }
				await Task.Delay(210);
			}

			// Step 4: Return player smoothly to original position
			if (heldRig != null && GodotObject.IsInstanceValid(heldRig))
			{
				Tween fadeRig = heldRig.CreateTween();
				fadeRig.TweenProperty(heldRig, "modulate:a", 0f, 0.12);
				FreeLater(fadeRig, heldRig);
				heldRig = null;
			}
			if (canMovePlayer && GodotObject.IsInstanceValid(playerNode))
			{
				Tween ret = playerNode!.CreateTween();
				ret.TweenProperty(playerNode, "global_position", origPlayerPos, 0.16).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
				await Task.Delay(165);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySpiritSwordComboAsync failed: {ex.Message}");
		}
		finally
		{
			if (canMovePlayer && GodotObject.IsInstanceValid(playerNode))
			{
				playerNode!.GlobalPosition = origPlayerPos;
			}
			if (heldRig != null && GodotObject.IsInstanceValid(heldRig))
			{
				heldRig.QueueFree();
			}
		}
	}

	/// <summary>
	/// Classic Isaac bomb placement: slide the multi-layer Repentance bomb onto the ground in front of the enemies,
	/// play the fuse sizzle sound, swell and flash faster over ~1.25s, then detonate.
	/// </summary>
	public static Task PlayIsaacPlacedBombAsync(Creature? actor, IReadOnlyList<Creature> enemies, bool hasHot = false, bool hasFast = false, bool hasGlitter = false)
	{
		return PlayIsaacPlacedBombAsync(actor, enemies, new BombVisualHelper.BombModifiers
		{
			Hot = hasHot,
			Fast = hasFast,
			Glitter = hasGlitter
		});
	}

	public static async Task PlayIsaacPlacedBombAsync(
		Creature? actor,
		IReadOnlyList<Creature> enemies,
		BombVisualHelper.BombModifiers mods,
		BombVisualHelper.BombVariant variantOverride = BombVisualHelper.BombVariant.Auto,
		int? sizeOverride = null)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			BombVisualHelper.ResolvedBombAppearance app = BombVisualHelper.ResolveAppearance(mods, variantOverride, sizeOverride);
			if (app.Variant == BombVisualHelper.BombVariant.Rocket)
			{
				await PlayRocketBombAsync(actor, enemies, mods, sizeOverride);
				return;
			}

			Node? parent = GetCombatVfxParent();
			Log.Info($"[IsaacPlugin.Bombs] Placing bomb: {app}");
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f)) + new Vector2(45f, 35f);

			float minX = float.MaxValue;
			float sumY = 0f;
			foreach (Creature e in enemies)
			{
				Vector2 c = GetCreatureCenter(e, new Vector2(1280f, 520f));
				if (c.X < minX) minX = c.X;
				sumY += c.Y;
			}
			float avgY = sumY / enemies.Count;
			Vector2 dest = new Vector2(Math.Max(start.X + 120f, minX - 115f), avgY + 42f);

			float baseScale = BombVisualHelper.GetDefaultScaleForTier(app.SizeTier);
			Node2D? bomb = null;
			if (parent != null)
			{
				bomb = BombVisualHelper.CreateBombVisualNode(mods, start, 134, variantOverride, sizeOverride, animateFuse: true);
				bomb.Scale = new Vector2(baseScale, baseScale);
				parent.AddChild(bomb);

				// Phase 1: push/slide the bomb onto the ground right in front of the enemies
				Vector2 hopMid = new Vector2((start.X + dest.X) * 0.5f, Math.Min(start.Y, dest.Y) - 36f);
				float slideDur = mods.Fast ? 0.11f : 0.16f;
				Tween slide = bomb.CreateTween();
				slide.TweenProperty(bomb, "global_position", hopMid, slideDur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
				slide.TweenProperty(bomb, "global_position", dest, slideDur).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
				slide.TweenProperty(bomb, "scale", new Vector2(baseScale * 1.11f, baseScale * 0.89f), 0.06);
				slide.TweenProperty(bomb, "scale", new Vector2(baseScale, baseScale), 0.08);
			}
			await Task.Delay(mods.Fast ? 300 : 440);

			// Phase 2: fuse ignited - sizzle sound + classic accelerating Isaac flash & swell
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.72f, mods.Fast ? 1.28f : 1.0f, 50);

			float speed = mods.Fast ? 0.5f : 1.0f;
			if (bomb != null && GodotObject.IsInstanceValid(bomb))
			{
				(Color pulseRed, Color pulseWhite) = BombVisualHelper.GetFuseFlashColors(mods);

				Tween fuse = bomb.CreateTween();
				// Slow pulse (returns to Colors.White so official pixel art stays crisp and true-colored)
				fuse.TweenProperty(bomb, "modulate", pulseRed, 0.12 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.09f, baseScale * 0.95f), 0.12 * speed);
				fuse.TweenProperty(bomb, "modulate", Colors.White, 0.12 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.02f, baseScale * 1.02f), 0.12 * speed);
				fuse.TweenProperty(bomb, "modulate", pulseRed, 0.12 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.12f, baseScale * 0.98f), 0.12 * speed);
				fuse.TweenProperty(bomb, "modulate", Colors.White, 0.12 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.05f, baseScale * 1.05f), 0.12 * speed);

				// Medium pulse
				fuse.TweenProperty(bomb, "modulate", pulseWhite, 0.09 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.19f, baseScale * 1.05f), 0.09 * speed);
				fuse.TweenProperty(bomb, "modulate", pulseRed, 0.09 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.11f, baseScale * 1.11f), 0.09 * speed);
				fuse.TweenProperty(bomb, "modulate", pulseWhite, 0.09 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.25f, baseScale * 1.12f), 0.09 * speed);
				fuse.TweenProperty(bomb, "modulate", pulseRed, 0.09 * speed);
				fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.18f, baseScale * 1.18f), 0.09 * speed);

				// Rapid final swell
				for (int i = 0; i < 3; i++)
				{
					float mult = 1.22f + i * 0.065f;
					fuse.TweenProperty(bomb, "modulate", pulseWhite, 0.06 * speed);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * (mult + 0.04f), baseScale * (mult - 0.03f)), 0.06 * speed);
					fuse.TweenProperty(bomb, "modulate", pulseRed, 0.06 * speed);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * mult, baseScale * mult), 0.06 * speed);
				}
			}
			await Task.Delay(mods.Fast ? 610 : 1220);

			// Phase 3: DETONATE!
			if (bomb != null && GodotObject.IsInstanceValid(bomb))
			{
				bomb.QueueFree();
			}
			RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.78f, mods.Glitter ? 1.32f : (app.SizeTier >= 2 ? 0.96f : 1.18f), 50);
			if (mods.Hot)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.72f, 1.0f, 40);
			}
			if (mods.BobsCurse)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.52f, 1.05f, 40);
			}
			if (parent != null)
			{
				float centerBlast = app.SizeTier >= 3 ? 4.3f : (app.SizeTier >= 2 ? 3.8f : 3.2f);
				float enemyBlast = app.SizeTier >= 3 ? 3.6f : (app.SizeTier >= 2 ? 3.2f : 2.6f);
				RelicPresentationHelper.PlayExplosionVfx(enemies[0], centerBlast);
				foreach (Creature e in enemies)
				{
					if (e.IsAlive)
					{
						RelicPresentationHelper.PlayExplosionVfx(e, enemyBlast);
					}
				}
			}
			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, app.SizeTier >= 2 ? ShakeDuration.Normal : ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayIsaacPlacedBombAsync failed: {ex.Message}");
		}
	}

	/// <summary>
	/// Fast Butt Bomb drop for No. 2 using official bombcostumes.xml variant="9" (poop + player overlays).
	/// </summary>
	public static async Task PlayNo2ButtBombAsync(Creature? actor, IReadOnlyList<Creature> enemies, BombVisualHelper.BombModifiers mods)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0)
		{
			return;
		}
		try
		{
			Node? parent = GetCombatVfxParent();
			if (parent == null)
			{
				return;
			}
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f)) + new Vector2(36f, 28f);
			Vector2 dest = GetCreatureCenter(enemies[0], new Vector2(1280f, 520f)) + new Vector2(-95f, 38f);
			BombVisualHelper.ResolvedBombAppearance app = BombVisualHelper.ResolveAppearance(mods, BombVisualHelper.BombVariant.Butt);
			float baseScale = BombVisualHelper.GetDefaultScaleForTier(app.SizeTier) * 0.92f;
			(Color pulsePeak, _) = BombVisualHelper.GetFuseFlashColors(mods);

			Node2D bomb = BombVisualHelper.CreateBombVisualNode(mods, start, 134, BombVisualHelper.BombVariant.Butt);
			bomb.Scale = new Vector2(baseScale, baseScale);
			parent.AddChild(bomb);

			Vector2 hopMid = new Vector2((start.X + dest.X) * 0.5f, Math.Min(start.Y, dest.Y) - 48f);
			Tween t = bomb.CreateTween();
			t.TweenProperty(bomb, "global_position", hopMid, 0.11).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
			t.TweenProperty(bomb, "global_position", dest, 0.11).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.In);
			t.TweenProperty(bomb, "modulate", pulsePeak, 0.06);
			t.Parallel().TweenProperty(bomb, "scale", new Vector2(baseScale * 1.18f, baseScale * 1.18f), 0.06);
			t.TweenProperty(bomb, "modulate", Colors.White, 0.06);
			FreeLater(t, bomb);
			await Task.Delay(350);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayNo2ButtBombAsync failed: {ex.Message}");
		}
	}

	public static Task PlayRocketBombAsync(Creature? actor, IReadOnlyList<Creature> enemies, float blastScale = 1.25f)
	{
		return PlayRocketBombAsync(actor, enemies, new BombVisualHelper.BombModifiers
		{
			Rocket = true,
			MrMega = blastScale >= 1.4f
		});
	}

	public static async Task PlayRocketBombAsync(Creature? actor, IReadOnlyList<Creature> enemies, BombVisualHelper.BombModifiers mods, int? sizeOverride = null)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 start = GetCreatureCenter(actor, new Vector2(420f, 520f));
			Vector2 dest = GetCreatureCenter(enemies[0], new Vector2(1280f, 520f));
			BombVisualHelper.ResolvedBombAppearance app = BombVisualHelper.ResolveAppearance(mods, BombVisualHelper.BombVariant.Rocket, sizeOverride);
			float baseScale = BombVisualHelper.GetDefaultScaleForTier(app.SizeTier);
			float blastScale = app.SizeTier >= 3 ? 1.75f : (app.SizeTier >= 2 ? 1.55f : 1.15f);

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_LAUNCH, 0.72f, 1.05f, 40);
			if (parent != null)
			{
				Node2D rocket = BombVisualHelper.CreateBombVisualNode(mods, start, 136, BombVisualHelper.BombVariant.Rocket, sizeOverride, animateFuse: true);
				rocket.Scale = new Vector2(baseScale, baseScale);
				// Official costumes/rocket.png points right (0 rad) with animated exhaust at the left tail
				rocket.Rotation = (dest - start).Angle();
				parent.AddChild(rocket);

				Tween t = rocket.CreateTween();
				t.TweenProperty(rocket, "global_position", dest, 0.22).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
				FreeLater(t, rocket);
			}
			await Task.Delay(230);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_EXPLODE, 0.80f, 1.0f, 40);
			if (mods.Hot)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.68f, 1.0f, 40);
			}
			foreach (Creature e in enemies)
			{
				if (e.IsAlive) RelicPresentationHelper.PlayExplosionVfx(e, 2.8f * blastScale);
			}
			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, app.SizeTier >= 2 ? ShakeDuration.Normal : ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayRocketBombAsync failed: {ex.Message}");
		}
	}

	public static Task PlayBrimstoneBombCrossAsync(Creature? centerEnemy, IReadOnlyList<Creature> enemies, bool isMega = false)
	{
		return BrimstoneLaserVfx.PlayCrossBombLasersAsync(centerEnemy, enemies, isMega);
	}

	public static async Task PlaySadBombTearsAsync(Creature? centerEnemy, IReadOnlyList<Creature> enemies, bool isBlood = false)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 center = GetCreatureCenter(centerEnemy ?? enemies[0], new Vector2(1280f, 520f));
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TEAR_DETONATOR, 0.68f, 1.05f, 40);
			Texture2D? tearTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_ICE_TEAR)
				?? EmbeddedAssetHelper.LoadTexture("vfx_isaac_bullet_atlas.png");
			if (parent != null && tearTex != null)
			{
				Color tearTint = isBlood
					? new Color(1.45f, 0.25f, 0.25f, 0.96f)
					: new Color(0.55f, 0.85f, 1.45f, 0.95f);
				int count = 8;
				for (int i = 0; i < count; i++)
				{
					float ang = i * (Mathf.Tau / count);
					Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
					Sprite2D tear = MakePixelSprite(tearTex, center, 136);
					tear.Scale = new Vector2(2.0f, 2.0f);
					tear.Modulate = tearTint;
					parent.AddChild(tear);

					Tween t = tear.CreateTween();
					t.TweenProperty(tear, "global_position", center + dir * 290f, 0.30).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
					t.Parallel().TweenProperty(tear, "modulate:a", 0f, 0.30);
					FreeLater(t, tear);
				}
			}
			await Task.Delay(140);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlaySadBombTearsAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayButtBombFartAsync(Creature? centerEnemy, IReadOnlyList<Creature> enemies, bool playSfx = true)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 center = GetCreatureCenter(centerEnemy ?? enemies[0], new Vector2(1280f, 520f));
			if (playSfx)
			{
				RelicPresentationHelper.PlayShortFartSfx(0.36f, 1.0f);
			}
			Texture2D? ringTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_FART_RING)
				?? EmbeddedAssetHelper.LoadTexture("vfx_isaac_fart.png");
			if (parent != null && ringTex != null)
			{
				Sprite2D fart = MakePixelSprite(ringTex, center, 135);
				fart.Scale = new Vector2(1.4f, 1.4f);
				fart.Modulate = new Color(0.85f, 0.95f, 0.45f, 0.92f);
				parent.AddChild(fart);

				Tween t = fart.CreateTween();
				t.TweenProperty(fart, "scale", new Vector2(5.2f, 5.2f), 0.34).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				t.Parallel().TweenProperty(fart, "modulate:a", 0f, 0.34);
				FreeLater(t, fart);
			}
			await Task.Delay(160);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayButtBombFartAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayGhostBombHauntAsync(Creature? centerEnemy, IReadOnlyList<Creature> enemies)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? ghostTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_GHOST);
			Vector2 start = GetCreatureCenter(centerEnemy ?? enemies[0], new Vector2(1280f, 520f)) + new Vector2(-80f, 0f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.58f, 1.25f, 40);
			if (parent != null && ghostTex != null)
			{
				int fw = Math.Min(32, ghostTex.GetWidth());
				int fh = Math.Min(32, ghostTex.GetHeight());
				int spawned = 0;
				foreach (Creature e in enemies)
				{
					if (!e.IsAlive) continue;
					if (spawned >= 2) break;
					spawned++;
					Vector2 dest = GetCreatureCenter(e, start + new Vector2(160f, 0f));
					Sprite2D ghost = MakePixelSprite(ghostTex, start, 136, new Rect2(0, 0, fw, fh));
					ghost.Scale = new Vector2(2.6f, 2.6f);
					ghost.Modulate = new Color(0.75f, 1.0f, 1.25f, 0.85f);
					parent.AddChild(ghost);

					Tween t = ghost.CreateTween();
					t.TweenProperty(ghost, "global_position", dest, 0.36).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
					t.Parallel().TweenProperty(ghost, "modulate:a", 0f, 0.38);
					FreeLater(t, ghost);
				}
			}
			await Task.Delay(180);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayGhostBombHauntAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayScatterMiniBombsAsync(Creature? centerEnemy, IReadOnlyList<Creature> enemies, BombVisualHelper.BombModifiers mods = default)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 origin = GetCreatureCenter(centerEnemy ?? enemies[0], new Vector2(1280f, 520f));
			if (parent != null)
			{
				// Scatter mini-bombs use official SizeTier 0 (32x32 small sprites) while inheriting player bomb synergies
				float miniScale = BombVisualHelper.GetDefaultScaleForTier(0);
				for (int i = 0; i < 2; i++)
				{
					float dir = i == 0 ? -1f : 1f;
					Vector2 dest = origin + new Vector2(dir * 120f, 35f);
					Vector2 mid = (origin + dest) * 0.5f + new Vector2(0f, -90f);
					Node2D mini = BombVisualHelper.CreateBombVisualNode(
						mods, origin, 134,
						variantOverride: BombVisualHelper.BombVariant.Normal,
						sizeOverride: 0,
						animateFuse: true);
					mini.Scale = new Vector2(miniScale, miniScale);
					parent.AddChild(mini);

					Tween t = mini.CreateTween();
					t.TweenProperty(mini, "global_position", mid, 0.12).SetEase(Tween.EaseType.Out);
					t.TweenProperty(mini, "global_position", dest, 0.12).SetEase(Tween.EaseType.In);
					FreeLater(t, mini);
				}
			}
			await Task.Delay(250);
			RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.60f, 1.38f, 40);
			foreach (Creature e in enemies)
			{
				if (e.IsAlive)
				{
					RelicPresentationHelper.PlayExplosionVfx(e, 1.7f);
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayScatterMiniBombsAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayBobsBrainLaunchAsync(Creature? actor, Creature target)
	{
		if (!CanPlay() || target == null) return;
		try
		{
			Node? parent = GetCombatVfxParent();
			Texture2D? brainTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOBS_BRAIN)
				?? EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOBS_HEAD);
			Vector2 start = GetCreatureCenter(actor, new Vector2(440f, 520f));
			Vector2 dest = GetCreatureCenter(target, new Vector2(1280f, 520f));
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.62f, 1.15f, 40);
			if (parent != null && brainTex != null)
			{
				Sprite2D brain = MakePixelSprite(brainTex, start, 136);
				brain.Scale = new Vector2(2.6f, 2.6f);
				parent.AddChild(brain);

				Tween t = brain.CreateTween();
				t.TweenProperty(brain, "global_position", dest, 0.24).SetTrans(Tween.TransitionType.Linear);
				t.Parallel().TweenProperty(brain, "rotation", 4.0f, 0.24);
				FreeLater(t, brain);
			}
			await Task.Delay(250);
			RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.72f, 1.12f, 40);
			RelicPresentationHelper.PlayExplosionVfx(target, 2.5f);
			try { NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayBobsBrainLaunchAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayMamaMegaBlastAsync(IReadOnlyList<Creature> enemies)
	{
		if (!CanPlay() || enemies == null || enemies.Count == 0) return;
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_EXPLODE, 0.90f, 0.72f, 20);
			RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.85f, 0.82f, 20);
			foreach (Creature e in enemies)
			{
				if (e.IsAlive) RelicPresentationHelper.PlayExplosionVfx(e, 4.4f);
			}
			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal); } catch { }
			await Task.Delay(320);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayMamaMegaBlastAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayEpicFetusStrikeAsync(Creature? target, IReadOnlyList<Creature> enemies, int shotCount = 1)
	{
		if (!CanPlay() || target == null) return;
		Sprite2D? crosshair = null;
		Sprite2D? shadow = null;
		try
		{
			Node? parent = GetCombatVfxParent();
			Vector2 feet = GetCreatureFeet(target, GetCreatureCenter(target, new Vector2(1280f, 520f)) + new Vector2(0f, 75f));
			Vector2 markPos = feet + new Vector2(0f, -10f);
			Texture2D? targetTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TARGET);
			Texture2D? missileTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_MISSILE);
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);

			// Phase 1: Spawn authentic Isaac red X crosshair under the enemy's feet & aim/lock on (~1.35s)
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DRSREMOTE_WARNING, 0.70f, 1.0f, 30);

			if (parent != null && shadowTex != null)
			{
				shadow = MakePixelSprite(shadowTex, markPos, 128);
				shadow.Scale = new Vector2(0.4f, 0.25f);
				shadow.Modulate = new Color(0f, 0f, 0f, 0.15f);
				parent.AddChild(shadow);
				Tween st = shadow.CreateTween();
				st.TweenProperty(shadow, "scale", new Vector2(2.6f, 1.4f), 1.35).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				st.Parallel().TweenProperty(shadow, "modulate:a", 0.65f, 1.35);
			}

			if (parent != null && targetTex != null)
			{
				crosshair = MakePixelSprite(targetTex, markPos, 134);
				crosshair.Scale = new Vector2(3.8f, 3.8f);
				crosshair.Modulate = new Color(1.0f, 0.22f, 0.22f, 1.0f);
				parent.AddChild(crosshair);

				// Classic Isaac Epic Fetus target lock-on blink & tightening sequence
				Tween ct = crosshair.CreateTween();
				ct.TweenProperty(crosshair, "scale", new Vector2(2.9f, 2.9f), 0.35).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				for (int blink = 0; blink < 6; blink++)
				{
					double halfBlink = blink < 3 ? 0.10 : 0.065;
					ct.TweenProperty(crosshair, "modulate", new Color(2.4f, 0.95f, 0.95f, 1.0f), halfBlink);
					ct.TweenProperty(crosshair, "modulate", new Color(1.0f, 0.15f, 0.15f, 1.0f), halfBlink);
				}
			}

			await Task.Delay(520);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_REMOTE_BEEP, 0.56f, 1.05f, 25);
			await Task.Delay(480);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_REMOTE_BEEP, 0.62f, 1.25f, 25);
			await Task.Delay(340);

			// Phase 2: Missile drops straight from the sky onto the red X mark
			int count = Math.Clamp(shotCount, 1, 3);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_LAUNCH, 0.72f, 0.92f, 30);

			if (parent != null && missileTex != null)
			{
				for (int i = 0; i < count; i++)
				{
					float offX = (i - (count - 1) * 0.5f) * 58f;
					Vector2 dropStart = markPos + new Vector2(offX, -760f);
					Vector2 dropEnd = markPos + new Vector2(offX, -18f);
					Sprite2D missile = MakePixelSprite(missileTex, dropStart, 138, EpicFetusMissileFrames[0]);
					missile.Scale = new Vector2(3.4f, 3.4f);
					parent.AddChild(missile);

					int f = 0;
					Tween flame = missile.CreateTween();
					flame.SetLoops(8);
					flame.TweenCallback(Callable.From(() =>
					{
						if (GodotObject.IsInstanceValid(missile))
						{
							f = 1 - f;
							missile.RegionRect = EpicFetusMissileFrames[f];
						}
					}));
					flame.TweenInterval(0.035);

					Tween mt = missile.CreateTween();
					if (i > 0) mt.TweenInterval(i * 0.06);
					mt.TweenProperty(missile, "global_position", dropEnd, 0.24).SetTrans(Tween.TransitionType.Expo).SetEase(Tween.EaseType.In);
					FreeLater(mt, missile);
				}
			}

			await Task.Delay(245 + (count - 1) * 60);

			if (crosshair != null && GodotObject.IsInstanceValid(crosshair))
			{
				crosshair.QueueFree();
				crosshair = null;
			}
			if (shadow != null && GodotObject.IsInstanceValid(shadow))
			{
				shadow.QueueFree();
				shadow = null;
			}

			// Phase 3: Detonation!
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_EXPLODE, 0.88f, 0.88f, 30);
			RelicPresentationHelper.PlayExplosionVfx(target, 4.2f);
			foreach (Creature e in enemies)
			{
				if (e.IsAlive && e != target)
				{
					RelicPresentationHelper.PlayExplosionVfx(e, 2.5f);
				}
			}
			try { NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short); } catch { }
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayEpicFetusStrikeAsync failed: {ex.Message}");
		}
		finally
		{
			if (crosshair != null && GodotObject.IsInstanceValid(crosshair)) crosshair.QueueFree();
			if (shadow != null && GodotObject.IsInstanceValid(shadow)) shadow.QueueFree();
		}
	}
}
