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
/// (siren_fx.png music notes, dark smoke clouds, crimson scream rings, blood tears, and blood burst explosions).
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

	private static bool CanRender =>
		!TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance != null && GodotObject.IsInstanceValid(NCombatRoom.Instance);

	private static Node? GetVfxRoot() =>
		NCombatRoom.Instance?.CombatVfxContainer ?? (Node?)NCombatRoom.Instance;

	private static Texture2D? LoadSirenFxTexture() =>
		ResourceLoader.Exists(SirenFxPath)
			? ResourceLoader.Load<Texture2D>(SirenFxPath, null, ResourceLoader.CacheMode.Reuse)
			: null;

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

		Texture2D? ringTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_light_ring.png")
			?? EmbeddedAssetHelper.LoadTexture("vfx_isaac_dark_ring.png");
		if (ringTex != null)
		{
			for (int wave = 0; wave < 3; wave++)
			{
				Sprite2D ring = new Sprite2D
				{
					Texture = ringTex,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					GlobalPosition = origin,
					Scale = new Vector2(0.45f, 0.45f),
					Modulate = wave % 2 == 0
						? new Color(1.0f, 0.20f, 0.36f, 0.92f)
						: new Color(0.85f, 0.12f, 0.55f, 0.85f),
					ZIndex = 90
				};
				root.AddChild(ring);

				Tween tw = ring.CreateTween();
				if (wave > 0)
				{
					tw.TweenInterval(wave * 0.14f);
				}
				tw.TweenProperty(ring, "scale", new Vector2(6.5f + wave * 1.4f, 6.5f + wave * 1.4f), 0.48f)
					.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
				tw.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.48f);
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
		Texture2D? tearTex = EmbeddedAssetHelper.LoadTexture("vfx_isaac_dark_matter_tear.png")
			?? EmbeddedAssetHelper.LoadTexture("vfx_godhead_tear.png");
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
				Scale = new Vector2(1.85f, 1.85f),
				Modulate = crimsonTint
					? new Color(1.0f, 0.18f, 0.30f, 0.96f)
					: new Color(0.92f, 0.15f, 0.28f, 0.96f),
				ZIndex = 93
			};
			root.AddChild(tear);

			Tween tw = tear.CreateTween();
			tw.TweenInterval(i * 0.045f);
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
		Texture2D? smokeTex = EmbeddedAssetHelper.LoadTexture("vfx_heretic_smoke_cloud.png")
			?? EmbeddedAssetHelper.LoadTexture("vfx_heretic_dark_smoke.png");
		if (root == null || smokeTex == null)
		{
			return;
		}

		for (int i = 0; i < puffs; i++)
		{
			float angle = (float)(i * Math.PI * 2.0 / puffs);
			Vector2 offset = new Vector2(Mathf.Cos(angle) * 78f, Mathf.Sin(angle) * 48f);

			Sprite2D puff = new Sprite2D
			{
				Texture = smokeTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				GlobalPosition = origin + offset * 0.25f,
				Scale = new Vector2(1.4f, 1.4f),
				Modulate = new Color(0.18f, 0.12f, 0.22f, 0.88f),
				ZIndex = 88
			};
			root.AddChild(puff);

			Tween tw = puff.CreateTween();
			tw.TweenProperty(puff, "global_position", origin + offset, 0.42f)
				.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.Parallel().TweenProperty(puff, "scale", new Vector2(2.6f, 2.6f), 0.42f);
			tw.Parallel().TweenProperty(puff, "modulate:a", 0f, 0.42f);
			tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(puff)) puff.QueueFree(); }));
		}
	}

	/// <summary>
	/// Cluster Swipe impact: blood explosion + radial tear splatter when hurled helpers crash into the player.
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
				GlobalPosition = impactPos,
				Scale = new Vector2(1.2f, 1.2f),
				Modulate = new Color(1.0f, 0.25f, 0.35f, 0.95f),
				ZIndex = 95
			};
			root.AddChild(burst);

			Tween tw = burst.CreateTween();
			tw.TweenProperty(burst, "scale", new Vector2(2.8f, 2.8f), 0.32f)
				.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
			tw.Parallel().TweenProperty(burst, "modulate:a", 0f, 0.32f);
			tw.TweenCallback(Callable.From(() => { if (GodotObject.IsInstanceValid(burst)) burst.QueueFree(); }));
		}

		PlayBlackSmokeBurst(impactPos, puffs: 5);
	}
}
