using System;
using System.Collections.Generic;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Authentic Repentance VFX suite for The Siren boss, using official spritesheets and embedded textures
/// (siren_fx.png music notes, cropped dark smoke clouds, crimson sonic rings, dark matter tears, and blood burst explosions).
/// </summary>
internal static class SirenVfxHelper
{
	private const string SirenFxPath = "res://BindingOfTheSpire/monsters/siren_fx.png";

	// Music note glyphs in the upper-right of 1024x1024 siren_fx.png
	private static readonly Rect2[] MusicNoteRects =
	[
		new Rect2(886f, 108f, 38f, 34f),
		new Rect2(886f, 152f, 38f, 34f),
		new Rect2(886f, 198f, 38f, 34f)
	];

	// vfx_isaac_light_ring.png (448x64, 7 frames 64x64)
	private static readonly Rect2[] LightRingFrames =
	[
		new Rect2(0, 0, 64, 64), new Rect2(64, 0, 64, 64), new Rect2(128, 0, 64, 64),
		new Rect2(192, 0, 64, 64), new Rect2(256, 0, 64, 64), new Rect2(320, 0, 64, 64),
		new Rect2(384, 0, 64, 64)
	];

	// vfx_isaac_dark_ring.png (128x64, 2 frames 64x64)
	private static readonly Rect2[] DarkRingFrames =
	[
		new Rect2(0, 0, 64, 64), new Rect2(64, 0, 64, 64)
	];

	// 002.006_dark matter tear.anm2 (256x128, MoveVert 64x64)
	private static readonly Rect2[] DarkMatterFrames =
	[
		new Rect2(0, 0, 64, 64), new Rect2(64, 0, 64, 64),
		new Rect2(128, 0, 64, 64), new Rect2(192, 0, 64, 64)
	];

	// 1000.141_smoke cloud.anm2 (432x72, 6 frames 72x72)
	private static readonly Rect2[] SmokeCloudFrames =
	[
		new Rect2(0, 0, 72, 72), new Rect2(72, 0, 72, 72), new Rect2(144, 0, 72, 72),
		new Rect2(216, 0, 72, 72), new Rect2(288, 0, 72, 72), new Rect2(360, 0, 72, 72)
	];

	// 1000.002_blood explosion.anm2 Poof (1024x512, 8 frames 64x64)
	private static readonly Rect2[] BloodExplosionFrames =
	[
		new Rect2(320, 0, 64, 64), new Rect2(384, 0, 64, 64), new Rect2(448, 0, 64, 64), new Rect2(512, 0, 64, 64),
		new Rect2(320, 64, 64, 64), new Rect2(384, 64, 64, 64), new Rect2(448, 64, 64, 64), new Rect2(512, 64, 64, 64)
	];

	private static bool CanRender =>
		!TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance != null && GodotObject.IsInstanceValid(NCombatRoom.Instance);

	private static Node? GetVfxRoot() =>
		NCombatRoom.Instance?.CombatVfxContainer ?? (Node?)NCombatRoom.Instance;

	private static Texture2D? LoadSirenFxTexture() =>
		ResourceLoader.Exists(SirenFxPath)
			? ResourceLoader.Load<Texture2D>(SirenFxPath, null, ResourceLoader.CacheMode.Reuse)
			: null;

	private static void PlayFrameSequence(Sprite2D sprite, Rect2[] frames, double frameSec, bool fadeTail = false, double delaySec = 0.0, bool autoFree = true)
	{
		Tween tw = sprite.CreateTween();
		if (delaySec > 0.0)
		{
			sprite.Visible = false;
			tw.TweenInterval(delaySec);
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.Visible = true;
				}
			}));
		}

		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 rect = frames[i];
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.RegionEnabled = true;
					sprite.RegionRect = rect;
				}
			}));
			tw.TweenInterval(frameSec);
		}

		if (fadeTail)
		{
			tw.TweenProperty(sprite, "modulate:a", 0f, 0.12);
		}
		if (autoFree)
		{
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.QueueFree();
				}
			}));
		}
	}

	public static Vector2 GetCreatureCenter(Creature? creature, Vector2 fallback)
	{
		if (creature == null || NCombatRoom.Instance == null)
		{
			return fallback;
		}
		try
		{
			NCreature? node = NCombatRoom.Instance.GetCreatureNode(creature);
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

	/// <summary>
	/// Singing / Charm / Music Notes: spawns curving violet-pink Repentance music notes from Siren toward targets.
	/// </summary>
	public static void PlayMusicNotesVolley(Vector2 origin, IReadOnlyList<Vector2> targets, int notesPerTarget = 4)
	{
		if (!CanRender)
		{
			return;
		}
		Node? root = GetVfxRoot();
		Texture2D? fxTex = LoadSirenFxTexture();
		Texture2D? fallbackTear = EmbeddedAssetHelper.LoadTexture("vfx_godhead_tear.png");
		if (root == null || (fxTex == null && fallbackTear == null))
		{
			return;
		}

		for (int t = 0; t < targets.Count; t++)
		{
			Vector2 dest = targets[t];
			for (int i = 0; i < notesPerTarget; i++)
			{
				Sprite2D note = new Sprite2D
				{
					Texture = fxTex ?? fallbackTear,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					GlobalPosition = origin + new Vector2(-20f + i * 10f, -40f + (i % 2 == 0 ? -18f : 18f)),
					Scale = new Vector2(1.9f, 1.9f),
					Modulate = i % 2 == 0
						? new Color(0.95f, 0.42f, 0.92f, 0.96f)
						: new Color(0.72f, 0.35f, 1.0f, 0.96f),
					ZIndex = 92
				};
				if (fxTex != null)
				{
					note.RegionEnabled = true;
					note.RegionRect = MusicNoteRects[i % MusicNoteRects.Length];
				}
				root.AddChild(note);

				float curveOffsetY = (i % 2 == 0 ? -115f : 115f) + (i - 1.5f) * 26f;
				Vector2 mid = origin.Lerp(dest, 0.48f) + new Vector2(0f, curveOffsetY);
				float delay = i * 0.08f;

				Tween tw = note.CreateTween();
				if (delay > 0f)
				{
					tw.TweenInterval(delay);
				}
				tw.TweenProperty(note, "global_position", mid, 0.24f)
					.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Sine);
				tw.Parallel().TweenProperty(note, "rotation", (i % 2 == 0 ? -0.35f : 0.35f), 0.24f);
				tw.TweenProperty(note, "global_position", dest, 0.22f)
					.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
				tw.Parallel().TweenProperty(note, "scale", new Vector2(2.4f, 2.4f), 0.22f);
				tw.TweenProperty(note, "modulate:a", 0f, 0.12f);
				tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(note)) note.QueueFree(); }));
			}
		}
	}

	/// <summary>
	/// Banshee Scream: expanding crimson sonic rings with splitting blood-red tears.
	/// </summary>
	public static void PlayCrimsonScreamRing(Vector2 origin, IReadOnlyList<Vector2> targets)
	{
		if (!CanRender)
		{
			return;
		}
		Node? root = GetVfxRoot();
		if (root == null)
		{
			return;
		}

		Texture2D? lightRingTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_light_ring.png");
		Texture2D? darkRingTex = lightRingTex == null ? EmbeddedAssetHelper.LoadTexture("vfx_isaac_dark_ring.png") : null;
		Texture2D? ringTex = lightRingTex ?? darkRingTex;
		Rect2[] ringFrames = lightRingTex != null ? LightRingFrames : DarkRingFrames;

		if (ringTex != null)
		{
			for (int wave = 0; wave < 3; wave++)
			{
				Sprite2D ring = new Sprite2D
				{
					Texture = ringTex,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					RegionEnabled = true,
					RegionRect = ringFrames[0],
					GlobalPosition = origin,
					Scale = new Vector2(1.1f, 1.1f),
					Modulate = wave % 2 == 0
						? new Color(1.0f, 0.22f, 0.38f, 0.92f)
						: new Color(0.88f, 0.16f, 0.58f, 0.85f),
					ZIndex = 90
				};
				root.AddChild(ring);

				double delay = wave * 0.14;
				PlayFrameSequence(ring, ringFrames, 0.06, fadeTail: false, delaySec: delay, autoFree: false);

				Tween tw = ring.CreateTween();
				if (delay > 0.0)
				{
					tw.TweenInterval(delay);
				}
				tw.TweenProperty(ring, "scale", new Vector2(5.4f + wave * 1.1f, 5.4f + wave * 1.1f), 0.46f)
					.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
				tw.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.46f);
				tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(ring)) ring.QueueFree(); }));
			}
		}

		PlayBloodFanVolley(origin, targets, fanCount: 6, crimsonTint: true);
	}

	/// <summary>
	/// Five-shot fan of blood/dark tears launched during Siren's Slash / Lunge Slash.
	/// </summary>
	public static void PlayBloodFanVolley(Vector2 origin, IReadOnlyList<Vector2> targets, int fanCount = 5, bool crimsonTint = false)
	{
		if (!CanRender)
		{
			return;
		}
		Node? root = GetVfxRoot();
		Texture2D? darkTearTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_dark_matter_tear.png");
		Texture2D? fallbackTex = darkTearTex == null ? EmbeddedAssetHelper.LoadTexture("vfx_godhead_tear.png") : null;
		Texture2D? tearTex = darkTearTex ?? fallbackTex;
		if (root == null || tearTex == null)
		{
			return;
		}

		Vector2 primaryTarget = targets.Count > 0 ? targets[0] : origin + new Vector2(-560f, 0f);
		for (int i = 0; i < fanCount; i++)
		{
			float spread = (i - (fanCount - 1) * 0.5f) * 44f;
			Vector2 dest = primaryTarget + new Vector2(0f, spread);

			Sprite2D tear = new Sprite2D
			{
				Texture = tearTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				GlobalPosition = origin,
				Scale = new Vector2(1.45f, 1.45f),
				Modulate = crimsonTint
					? new Color(1.0f, 0.18f, 0.30f, 0.96f)
					: new Color(0.92f, 0.15f, 0.28f, 0.96f),
				ZIndex = 93
			};
			if (darkTearTex != null)
			{
				tear.RegionEnabled = true;
				tear.RegionRect = DarkMatterFrames[i % DarkMatterFrames.Length];
			}
			root.AddChild(tear);

			double delay = i * 0.045;
			if (darkTearTex != null)
			{
				PlayFrameSequence(tear, DarkMatterFrames, 0.065, fadeTail: false, delaySec: delay, autoFree: false);
			}

			Tween tw = tear.CreateTween();
			if (delay > 0.0)
			{
				tw.TweenInterval(delay);
			}
			tw.TweenProperty(tear, "global_position", dest, 0.28f)
				.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
			tw.TweenProperty(tear, "modulate:a", 0f, 0.10f);
			tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(tear)) tear.QueueFree(); }));
		}
	}

	/// <summary>
	/// Black smoke / creep burst used when summoning helpers or submerging underground.
	/// </summary>
	public static void PlayBlackSmokeBurst(Vector2 origin, int puffs = 7)
	{
		if (!CanRender)
		{
			return;
		}
		Node? root = GetVfxRoot();
		Texture2D? smokeTex = EmbeddedAssetHelper.LoadTexture("vfx_heretic_smoke_cloud.png");
		if (root == null || smokeTex == null)
		{
			return;
		}

		for (int i = 0; i < puffs; i++)
		{
			float angle = (float)(i * Math.PI * 2.0 / puffs);
			Vector2 offset = new Vector2(Mathf.Cos(angle) * 86f, Mathf.Sin(angle) * 54f);

			Sprite2D puff = new Sprite2D
			{
				Texture = smokeTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = SmokeCloudFrames[0],
				GlobalPosition = origin + offset * 0.25f,
				Scale = new Vector2(1.8f, 1.8f),
				Modulate = new Color(0.24f, 0.14f, 0.30f, 0.88f),
				ZIndex = 88
			};
			root.AddChild(puff);

			PlayFrameSequence(puff, SmokeCloudFrames, 0.06, fadeTail: false, delaySec: 0.0, autoFree: false);

			Tween tw = puff.CreateTween();
			tw.TweenProperty(puff, "global_position", origin + offset, 0.40f)
				.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.Parallel().TweenProperty(puff, "scale", new Vector2(2.6f, 2.6f), 0.40f);
			tw.Parallel().TweenProperty(puff, "modulate:a", 0f, 0.40f);
			tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(puff)) puff.QueueFree(); }));
		}
	}

	/// <summary>
	/// Cluster Swipe impact: cropped blood explosion animation + black smoke when hurled helpers crash into the player.
	/// </summary>
	public static void PlayHelperCrashBurst(Vector2 impactPos)
	{
		if (!CanRender)
		{
			return;
		}
		Node? root = GetVfxRoot();
		if (root == null)
		{
			return;
		}

		Texture2D? burstTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_blood_explosion.png");
		if (burstTex != null)
		{
			Sprite2D burst = new Sprite2D
			{
				Texture = burstTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = BloodExplosionFrames[0],
				GlobalPosition = impactPos,
				Scale = new Vector2(3.2f, 3.2f),
				Modulate = new Color(1.0f, 0.32f, 0.40f, 0.95f),
				ZIndex = 95
			};
			root.AddChild(burst);

			PlayFrameSequence(burst, BloodExplosionFrames, 0.045, fadeTail: true, delaySec: 0.0, autoFree: true);
		}

		PlayBlackSmokeBurst(impactPos, puffs: 5);
	}
}
