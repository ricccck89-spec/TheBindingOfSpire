using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Full Binding of Isaac: Repentance combat VFX &amp; SFX presenter for The Heretic (905.000) and Cultists (885.000).
/// Strictly uses authentic embedded Repentance spritesheets, official heretic.png pentagram, and WAV SFX.
/// </summary>
internal static class HereticVfxHelper
{
	// Official heretic.png pentagram (1000.162_heretic pentagram.anm2)
	private const string HereticSheetPath = "res://BindingOfTheSpire/monsters/heretic.png";
	private static readonly Rect2 OfficialPentagramRegion = new(576f, 0f, 256f, 128f);

	// Verified 6 purple fire frames inside effect_005_fire_purple.png (384x96)
	public static readonly Rect2[] PurpleFireFrames =
	[
		new(0, 0, 48, 48), new(48, 0, 48, 48), new(96, 0, 48, 48),
		new(144, 0, 48, 48), new(192, 0, 48, 48), new(240, 0, 48, 48)
	];

	// Verified fireplace base frames inside grid_fireplace_purple.png (128x128)
	public static readonly Rect2[] FireplaceLitFrames =
	[
		new(0, 0, 32, 32), new(32, 32, 32, 32), new(0, 32, 32, 32)
	];
	public static readonly Rect2 FireplaceUnlitRegion = new(32f, 0f, 32f, 32f);

	// 1000.147_fire jet purple.anm2 (480x96, 9 non-empty frames 48x96, pivot 24,82)
	private static readonly Rect2[] FireJetPurpleFrames =
	[
		new(0, 0, 48, 96), new(48, 0, 48, 96), new(96, 0, 48, 96),
		new(144, 0, 48, 96), new(192, 0, 48, 96), new(240, 0, 48, 96),
		new(288, 0, 48, 96), new(336, 0, 48, 96), new(384, 0, 48, 96)
	];

	// Official Brimstone frames matching BrimstoneCard.cs (vfx_brimstone_laser.png 192x64, vfx_brimstone_impact.png 128x128, vfx_brimstone_ball.png 320x240)
	private static readonly Rect2[] BrimstoneBodyFrames =
	[
		new(0, 0, 32, 64), new(32, 0, 32, 64), new(64, 0, 32, 64), new(96, 0, 32, 64)
	];
	private static readonly Rect2[] BrimstoneCapFrames =
	[
		new(128, 0, 32, 32), new(160, 0, 32, 32), new(128, 32, 32, 32), new(160, 32, 32, 32)
	];
	private static readonly Rect2[] BrimstoneImpactFrames =
	[
		new(0, 16, 64, 48), new(64, 16, 64, 48), new(0, 80, 64, 48), new(64, 80, 64, 48)
	];
	private static readonly Rect2[] BrimstoneBallIdleFrames =
	[
		new(0, 0, 80, 80), new(80, 0, 80, 80), new(160, 0, 80, 80), new(240, 0, 80, 80)
	];
	private static readonly Rect2[] BrimstoneBallBurstFrames =
	[
		new(0, 80, 80, 80), new(80, 80, 80, 80), new(160, 80, 80, 80), new(240, 80, 80, 80)
	];
	private static readonly Rect2 BrimstoneSwirlVortexRect = new(0f, 128f, 128f, 128f);

	private const string PurpleBrimstoneShaderCode = @"
shader_type canvas_item;

void fragment() {
    vec4 tex = texture(TEXTURE, UV);
    float lum = clamp(tex.r * 0.80 + tex.g * 0.15 + tex.b * 0.05, 0.0, 1.0);
    float hot = max(tex.g, tex.b);
    vec3 darkEdge = vec3(0.20, 0.03, 0.34);
    vec3 midPurple = vec3(0.68, 0.14, 0.98);
    vec3 brightCore = vec3(0.96, 0.72, 1.00);
    vec3 col = mix(darkEdge, midPurple, smoothstep(0.16, 0.76, lum));
    col = mix(col, brightCore, smoothstep(0.20, 0.82, hot + max(0.0, lum - 0.82) * 1.45));
    COLOR = vec4(col * COLOR.rgb, tex.a * COLOR.a);
}
";
	private static Shader? _purpleBrimstoneShader;

	private static ShaderMaterial CreatePurpleBrimstoneMaterial()
	{
		_purpleBrimstoneShader ??= new Shader { Code = PurpleBrimstoneShaderCode };
		return new ShaderMaterial { Shader = _purpleBrimstoneShader };
	}

	private sealed record ChainSegmentVisual(
		Node2D SegmentRoot,
		List<Sprite2D> BodySegments,
		Sprite2D? StartCap,
		Sprite2D? EndImpact,
		CpuParticles2D? Spray);

	// 1000.141_smoke cloud.anm2 (432x72, 6 frames 72x72)
	private static readonly Rect2[] SmokeCloudFrames =
	[
		new(0, 0, 72, 72), new(72, 0, 72, 72), new(144, 0, 72, 72),
		new(216, 0, 72, 72), new(288, 0, 72, 72), new(360, 0, 72, 72)
	];

	// 1000.203_spawn pentagram.anm2 (704x64, 10 frames 64x64)
	private static readonly Rect2[] SpawnPentagramFrames =
	[
		new(0, 0, 64, 64), new(64, 0, 64, 64), new(128, 0, 64, 64), new(192, 0, 64, 64), new(256, 0, 64, 64),
		new(320, 0, 64, 64), new(384, 0, 64, 64), new(448, 0, 64, 64), new(576, 0, 64, 64), new(640, 0, 64, 64)
	];

	// 1000.097_impact.anm2 (256x256, 6 frames 64x64)
	private static readonly Rect2[] ImpactFrames =
	[
		new(128, 64, 64, 64), new(192, 64, 64, 64), new(0, 128, 64, 64),
		new(64, 128, 64, 64), new(128, 128, 64, 64), new(192, 128, 64, 64)
	];

	private static readonly Color HereticPurple = new(0.88f, 0.28f, 1.0f, 0.96f);
	private static readonly Color HereticBrightLavender = new(0.96f, 0.72f, 1.0f, 1.0f);
	private static readonly Color DarkVioletSmoke = new(0.26f, 0.14f, 0.34f, 0.82f);

	private static bool CanRender =>
		!TestMode.IsOn && !NonInteractiveMode.IsActive && NCombatRoom.Instance != null && GodotObject.IsInstanceValid(NCombatRoom.Instance);

	private static Control? GetContainer()
	{
		if (!CanRender)
		{
			return null;
		}
		Control? c = NCombatRoom.Instance?.CombatVfxContainer;
		return c != null && GodotObject.IsInstanceValid(c) ? c : null;
	}

	private static Sprite2D CreatePixelSprite(Control parent, Texture2D tex, Vector2 globalPos, int zIndex, Rect2? region = null, bool centered = true)
	{
		Sprite2D spr = new Sprite2D
		{
			Texture = tex,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			Centered = centered,
			ZIndex = zIndex
		};
		if (region.HasValue)
		{
			spr.RegionEnabled = true;
			spr.RegionRect = region.Value;
		}
		parent.AddChild(spr);
		spr.GlobalPosition = globalPos;
		return spr;
	}

	private static void PlayFrameSequence(Sprite2D spr, Rect2[] frames, double frameSec, bool fadeTail = true, Color? baseColor = null, double delaySec = 0.0)
	{
		Color c = baseColor ?? spr.Modulate;
		Tween tw = spr.CreateTween();
		if (delaySec > 0.0)
		{
			spr.Visible = false;
			tw.TweenInterval(delaySec);
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(spr))
				{
					spr.Visible = true;
				}
			}));
		}
		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 r = frames[i];
			float alpha = (fadeTail && frames.Length > 3 && i >= frames.Length - 2)
				? c.A * (1f - (i - (frames.Length - 3)) / 3f)
				: c.A;
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(spr))
				{
					spr.RegionRect = r;
					spr.Modulate = new Color(c.R, c.G, c.B, Math.Max(0f, alpha));
				}
			}));
			tw.TweenInterval(frameSec);
		}
		tw.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.QueueFree();
			}
		}));
	}

	private static void Shake(ShakeStrength strength, ShakeDuration duration = ShakeDuration.Short)
	{
		try
		{
			NGame.Instance?.ScreenShake(strength, duration);
		}
		catch
		{
		}
	}

	public static void SpawnSmokePuff(Vector2 globalPos, float scale = 2.0f, Vector2? drift = null, Color? tint = null)
	{
		try
		{
			Control? parent = GetContainer();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_HERETIC_SMOKE_CLOUD);
			if (parent == null || tex == null)
			{
				return;
			}

			Color col = tint ?? DarkVioletSmoke;
			Sprite2D spr = CreatePixelSprite(parent, tex, globalPos, 118, SmokeCloudFrames[0]);
			spr.Scale = Vector2.One * scale;
			spr.Modulate = col;
			spr.Rotation = (EmbeddedAssetHelper.NextVisualInt(360) * MathF.PI) / 180f;
			PlayFrameSequence(spr, SmokeCloudFrames, 0.055, fadeTail: true, baseColor: col);
			if (drift.HasValue)
			{
				Tween mt = spr.CreateTween().SetParallel();
				mt.TweenProperty(spr, "global_position", globalPos + drift.Value, 0.36f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				mt.TweenProperty(spr, "scale", Vector2.One * (scale * 1.25f), 0.36f);
			}
		}
		catch
		{
		}
	}

	private static void SpawnDarkSmokeTrail(Vector2 globalPos, float scale = 2.0f)
	{
		Control? parent = GetContainer();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_HERETIC_DARK_SMOKE);
		if (parent == null || tex == null)
		{
			return;
		}
		int frame = EmbeddedAssetHelper.NextVisualInt(2);
		Sprite2D spr = CreatePixelSprite(parent, tex, globalPos, 114, new Rect2(frame * 48, 0, 48, 48));
		spr.Scale = Vector2.One * scale;
		spr.Modulate = new Color(0.32f, 0.14f, 0.42f, 0.72f);
		Tween t = spr.CreateTween().SetParallel();
		t.TweenProperty(spr, "scale", Vector2.One * (scale * 1.35f), 0.28f);
		t.TweenProperty(spr, "modulate:a", 0f, 0.28f);
		t.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.QueueFree();
			}
		}));
	}

	public static void SpawnPurpleFireJet(Vector2 floorPos, float scale = 2.4f, float delaySec = 0f)
	{
		try
		{
			Control? parent = GetContainer();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_HERETIC_FIRE_JET_PURPLE);
			if (parent == null || tex == null)
			{
				return;
			}

			Sprite2D jet = CreatePixelSprite(parent, tex, floorPos, 126, FireJetPurpleFrames[0], centered: false);
			jet.Offset = new Vector2(-24f, -82f);
			jet.Scale = Vector2.One * scale;
			PlayFrameSequence(jet, FireJetPurpleFrames, 0.056, fadeTail: true, delaySec: delaySec);

			// Subtle additive purple floor glow synchronized with the pillar
			Sprite2D glow = CreatePixelSprite(parent, tex, floorPos, 127, FireJetPurpleFrames[0], centered: false);
			glow.Offset = new Vector2(-24f, -82f);
			glow.Scale = new Vector2(scale * 1.1f, scale * 0.96f);
			glow.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
			Color glowCol = new(0.65f, 0.24f, 1.0f, 0.45f);
			glow.Modulate = glowCol;
			PlayFrameSequence(glow, FireJetPurpleFrames, 0.056, fadeTail: true, baseColor: glowCol, delaySec: delaySec);
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] SpawnPurpleFireJet failed: {ex.Message}");
		}
	}

	public static void SpawnPurpleFireLine(Vector2 originFloor, Vector2 direction, int steps = 4, float stepSpacing = 78f, float stepDelay = 0.055f, float scale = 2.3f)
	{
		if (!CanRender)
		{
			return;
		}
		Vector2 dir = direction.LengthSquared() > 0.001f ? direction.Normalized() : Vector2.Left;
		for (int s = 1; s <= steps; s++)
		{
			Vector2 pos = originFloor + dir * (s * stepSpacing);
			SpawnPurpleFireJet(pos, scale * (1.0f - (s - 1) * 0.06f), (s - 1) * stepDelay);
		}
	}

	private static void SpawnMiniPentagram(Vector2 floorPos, float scale = 2.5f)
	{
		Control? parent = GetContainer();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_PENTAGRAM);
		if (parent == null || tex == null)
		{
			return;
		}

		Sprite2D p = CreatePixelSprite(parent, tex, floorPos, 40, SpawnPentagramFrames[0]);
		p.Scale = new Vector2(scale, scale * 0.58f);
		p.Modulate = new Color(0.90f, 0.34f, 1.0f, 0.92f);
		PlayFrameSequence(p, SpawnPentagramFrames, 0.065, fadeTail: true, baseColor: p.Modulate);
	}

	public static Sprite2D? SpawnHereticPentagram(Vector2 bossFloorPos)
	{
		try
		{
			Control? parent = GetContainer();
			if (parent == null || !ResourceLoader.Exists(HereticSheetPath))
			{
				return null;
			}
			Texture2D? tex = ResourceLoader.Load<Texture2D>(HereticSheetPath);
			if (tex == null)
			{
				return null;
			}

			Sprite2D pent = CreatePixelSprite(parent, tex, bossFloorPos + new Vector2(0f, -18f), 34, OfficialPentagramRegion);
			pent.Scale = new Vector2(2.6f, 2.6f);
			pent.Modulate = new Color(0.95f, 0.45f, 1.0f, 0.0f);

			Tween intro = pent.CreateTween();
			intro.TweenProperty(pent, "modulate:a", 0.85f, 0.45f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			intro.TweenCallback(Callable.From(() =>
			{
				if (!GodotObject.IsInstanceValid(pent))
				{
					return;
				}
				Tween pulse = pent.CreateTween().SetLoops();
				pulse.TweenProperty(pent, "modulate:a", 0.52f, 0.9f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
				pulse.TweenProperty(pent, "modulate:a", 0.90f, 0.9f).SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
			}));
			return pent;
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] SpawnHereticPentagram failed: {ex.Message}");
			return null;
		}
	}

	public static void PlaySummonRitualVfx(Vector2 bossCenter, IReadOnlyList<Vector2> cultistFloors, Sprite2D? pentagram)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			if (parent == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.72f, 0.92f, 60);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.76f, 0.95f, 60);

			if (pentagram != null && GodotObject.IsInstanceValid(pentagram))
			{
				Tween pt = pentagram.CreateTween();
				pt.TweenProperty(pentagram, "modulate", new Color(1.6f, 0.7f, 1.9f, 1f), 0.18f);
				pt.TweenProperty(pentagram, "modulate", new Color(0.95f, 0.45f, 1.0f, 0.85f), 0.42f);
			}

			foreach (Vector2 cFloor in cultistFloors)
			{
				SpawnMiniPentagram(cFloor, 2.5f);
				SpawnSmokePuff(cFloor + new Vector2(0f, -45f), 2.3f, new Vector2(0f, -35f));
				SpawnPurpleFireJet(cFloor, 2.1f, 0.08f);

				// Occult summoning beam line from Heretic to each cultist
				Line2D link = new Line2D
				{
					Width = 10f,
					DefaultColor = new Color(0.92f, 0.35f, 1.0f, 0.9f),
					Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
					ZIndex = 120
				};
				parent.AddChild(link);
				link.Points = [link.ToLocal(bossCenter), link.ToLocal(cFloor + new Vector2(0f, -70f))];
				Tween lt = link.CreateTween().SetParallel();
				lt.TweenProperty(link, "width", 0f, 0.45f);
				lt.TweenProperty(link, "modulate:a", 0f, 0.45f);
				lt.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(link))
					{
						link.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlaySummonRitualVfx failed: {ex.Message}");
		}
	}

	public static void PlayCultistChantVfx(Vector2 cultistFloor, Vector2 bossCenter)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? fireTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
			if (parent == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.48f, 1.15f, 80);
			SpawnMiniPentagram(cultistFloor, 1.9f);
			SpawnDarkSmokeTrail(cultistFloor + new Vector2(0f, -65f), 1.9f);

			if (fireTex == null)
			{
				return;
			}
			Vector2 start = cultistFloor + new Vector2(0f, -75f);
			for (int i = 0; i < 4; i++)
			{
				Sprite2D wisp = CreatePixelSprite(parent, fireTex, start, 128, PurpleFireFrames[i % PurpleFireFrames.Length]);
				wisp.Scale = new Vector2(1.05f, 1.05f);
				wisp.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
				float delay = i * 0.06f;
				Vector2 ctrl = (start + bossCenter) * 0.5f + new Vector2(0f, -85f - i * 24f);
				Tween tw = wisp.CreateTween();
				tw.TweenInterval(delay);
				tw.TweenMethod(Callable.From<float>(u =>
				{
					if (!GodotObject.IsInstanceValid(wisp))
					{
						return;
					}
					float inv = 1f - u;
					wisp.GlobalPosition = inv * inv * start + 2f * inv * u * ctrl + u * u * bossCenter;
					wisp.RegionRect = PurpleFireFrames[(i + (int)(u * 10f)) % PurpleFireFrames.Length];
				}), 0f, 1f, 0.34f);
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(wisp))
					{
						wisp.QueueFree();
					}
				}));
			}
		}
		catch
		{
		}
	}

	public static async Task PlayCultistBoltVfxAsync(Vector2 cultistCenter, Vector2 targetCenter)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? fireTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
			if (parent == null || fireTex == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.50f, 1.25f, 50);
			Sprite2D bolt = CreatePixelSprite(parent, fireTex, cultistCenter, 132, PurpleFireFrames[0]);
			bolt.Scale = new Vector2(1.65f, 1.65f);

			Vector2 mid = (cultistCenter + targetCenter) * 0.5f + new Vector2(0f, -55f);
			int lastTrail = -1;
			Tween tw = bolt.CreateTween();
			tw.TweenMethod(Callable.From<float>(u =>
			{
				if (!GodotObject.IsInstanceValid(bolt))
				{
					return;
				}
				float inv = 1f - u;
				Vector2 pos = inv * inv * cultistCenter + 2f * inv * u * mid + u * u * targetCenter;
				bolt.GlobalPosition = pos;
				bolt.RegionRect = PurpleFireFrames[(int)(u * 12f) % PurpleFireFrames.Length];
				int bucket = (int)(u * 5f);
				if (bucket != lastTrail)
				{
					lastTrail = bucket;
					SpawnDarkSmokeTrail(pos, 1.2f);
				}
			}), 0f, 1f, 0.28f);

			await Task.Delay(290);
			if (GodotObject.IsInstanceValid(bolt))
			{
				bolt.QueueFree();
			}
			SpawnPurpleFireJet(targetCenter + new Vector2(0f, 55f), 1.9f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.58f, 1.1f, 45);
		}
		catch
		{
		}
	}

	public static void PlayMaterializeTransitionVfx(Vector2 bossFloorPos, Sprite2D? pentagram)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.80f, 0.85f, 40);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FIRE_RUSH, 0.78f, 1.0f, 40);
			Shake(ShakeStrength.Strong, ShakeDuration.Short);

			if (pentagram != null && GodotObject.IsInstanceValid(pentagram))
			{
				Tween pt = pentagram.CreateTween().SetParallel();
				pt.TweenProperty(pentagram, "scale", new Vector2(3.8f, 3.8f), 0.45f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				pt.TweenProperty(pentagram, "modulate:a", 0f, 0.45f);
				pt.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(pentagram))
					{
						pentagram.QueueFree();
					}
				}));
			}

			for (int i = 0; i < 8; i++)
			{
				float ang = i * MathF.PI * 0.25f;
				Vector2 offset = new Vector2(MathF.Cos(ang) * 115f, MathF.Sin(ang) * 48f);
				SpawnPurpleFireJet(bossFloorPos + offset, 2.35f, i * 0.02f);
				SpawnSmokePuff(bossFloorPos + offset + new Vector2(0f, -40f), 2.1f, offset * 0.65f);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayMaterializeTransitionVfx failed: {ex.Message}");
		}
	}

	public static async Task PlayFireballVolleyVfxAsync(Vector2 bossCenter, IReadOnlyList<Vector2> targetFloors)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? targetTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TARGET);
			Texture2D? fireTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);
			if (parent == null || fireTex == null)
			{
				return;
			}

			Vector2 primaryFloor = targetFloors.Count > 0 ? targetFloors[0] : bossCenter + new Vector2(-560f, 120f);
			const int count = 7;
			Vector2[] landings = new Vector2[count];
			Sprite2D?[] markers = new Sprite2D?[count];

			// Step A: mark all 7 landing spots on the ground (exact wiki!)
			Vector2[] spread =
			[
				new(-170f, -35f), new(-85f, 38f), new(0f, -12f),
				new(95f, 45f), new(175f, -25f), new(-45f, -65f), new(65f, -55f)
			];
			for (int i = 0; i < count; i++)
			{
				landings[i] = primaryFloor + spread[i];
				if (targetTex != null)
				{
					Sprite2D m = CreatePixelSprite(parent, targetTex, landings[i], 42);
					m.Scale = new Vector2(2.3f, 1.45f);
					m.Modulate = new Color(0.95f, 0.32f, 1.0f, 0.85f);
					Tween mt = m.CreateTween().SetLoops();
					mt.TweenProperty(m, "scale", new Vector2(2.75f, 1.75f), 0.14f);
					mt.TweenProperty(m, "scale", new Vector2(2.2f, 1.38f), 0.14f);
					markers[i] = m;
				}
			}

			// Step B: lob 7 parabolic animated purple fireballs, each bursting into 6 radial fire jets on landing!
			for (int i = 0; i < count; i++)
			{
				int idx = i;
				Vector2 land = landings[idx];
				Sprite2D? marker = markers[idx];

				Sprite2D? shadow = null;
				if (shadowTex != null)
				{
					shadow = CreatePixelSprite(parent, shadowTex, new Vector2(bossCenter.X, land.Y), 44);
					shadow.Scale = new Vector2(0.55f, 0.45f);
					shadow.Modulate = new Color(0f, 0f, 0f, 0.46f);
				}

				Sprite2D ball = CreatePixelSprite(parent, fireTex, bossCenter, 132, PurpleFireFrames[0]);
				ball.Scale = new Vector2(2.0f, 2.0f);
				Vector2 mid = (bossCenter + land) * 0.5f + new Vector2(0f, -240f - (idx % 2) * 55f);

				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.38f, 1.25f + (idx % 3) * 0.08f, 45);
				Tween tw = ball.CreateTween();
				tw.TweenMethod(Callable.From<float>(u =>
				{
					if (!GodotObject.IsInstanceValid(ball))
					{
						return;
					}
					float inv = 1f - u;
					ball.GlobalPosition = inv * inv * bossCenter + 2f * inv * u * mid + u * u * (land + new Vector2(0f, -24f));
					ball.RegionRect = PurpleFireFrames[(idx + (int)(u * 14f)) % PurpleFireFrames.Length];
					if (shadow != null && GodotObject.IsInstanceValid(shadow))
					{
						shadow.GlobalPosition = new Vector2(Mathf.Lerp(bossCenter.X, land.X, u), land.Y);
					}
				}), 0f, 1f, 0.34f);
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(ball))
					{
						ball.QueueFree();
					}
					if (marker != null && GodotObject.IsInstanceValid(marker))
					{
						marker.QueueFree();
					}
					if (shadow != null && GodotObject.IsInstanceValid(shadow))
					{
						shadow.QueueFree();
					}
					// Exact wiki: burst into 6 fires spreading out in a radial pattern!
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.62f, 0.96f + (idx % 3) * 0.06f, 45);
					Shake(ShakeStrength.Weak, ShakeDuration.Short);
					SpawnSmokePuff(land + new Vector2(0f, -28f), 1.6f);
					for (int k = 0; k < 6; k++)
					{
						float ang = k * (MathF.PI / 3f);
						Vector2 offset = new Vector2(MathF.Cos(ang) * 56f, MathF.Sin(ang) * 28f);
						SpawnPurpleFireJet(land + offset, 1.85f, 0.0f);
					}
				}));
				await Task.Delay(68);
			}

			await Task.Delay(390);
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayFireballVolleyVfxAsync failed: {ex.Message}");
		}
	}

	public static (Sprite2D? Marker, Sprite2D? Shadow) PlayDivebombTelegraph(Vector2 landingFloorPos)
	{
		try
		{
			Control? parent = GetContainer();
			if (parent == null)
			{
				return (null, null);
			}

			Sprite2D? marker = null;
			Texture2D? targetTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TARGET);
			if (targetTex != null)
			{
				marker = CreatePixelSprite(parent, targetTex, landingFloorPos, 43);
				marker.Scale = new Vector2(3.8f, 2.3f);
				marker.Modulate = new Color(1.0f, 0.30f, 1.0f, 0.90f);
				Tween mt = marker.CreateTween().SetLoops();
				mt.TweenProperty(marker, "scale", new Vector2(4.5f, 2.75f), 0.12f);
				mt.TweenProperty(marker, "scale", new Vector2(3.6f, 2.15f), 0.12f);
			}

			Sprite2D? shadow = null;
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);
			if (shadowTex != null)
			{
				shadow = CreatePixelSprite(parent, shadowTex, landingFloorPos, 42);
				shadow.Scale = new Vector2(0.8f, 0.65f);
				shadow.Modulate = new Color(0f, 0f, 0f, 0.55f);
				Tween st = shadow.CreateTween();
				st.TweenProperty(shadow, "scale", new Vector2(2.4f, 1.85f), 0.42f);
			}

			return (marker, shadow);
		}
		catch
		{
			return (null, null);
		}
	}

	public static void ClearDivebombTelegraph((Sprite2D? Marker, Sprite2D? Shadow) handle)
	{
		if (handle.Marker != null && GodotObject.IsInstanceValid(handle.Marker))
		{
			handle.Marker.QueueFree();
		}
		if (handle.Shadow != null && GodotObject.IsInstanceValid(handle.Shadow))
		{
			handle.Shadow.QueueFree();
		}
	}

	public static void PlayDivebombImpactVfx(Vector2 landingFloorPos)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_STONE_IMPACT_1, 0.85f, 0.85f, 35);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FIRE_RUSH, 0.82f, 1.0f, 35);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.78f, 0.92f, 35);
			Shake(ShakeStrength.Strong, ShakeDuration.Normal);

			for (int i = 0; i < 6; i++)
			{
				float ang = i * (MathF.PI / 3f);
				SpawnSmokePuff(landingFloorPos + new Vector2(MathF.Cos(ang) * 42f, -25f), 2.3f, new Vector2(MathF.Cos(ang) * 140f, MathF.Sin(ang) * 55f));
			}

			// Exact wiki: radial burst of 8 lines of purple fire where it lands!
			for (int i = 0; i < 8; i++)
			{
				float ang = i * MathF.PI * 0.25f;
				Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.48f);
				SpawnPurpleFireLine(landingFloorPos, dir, steps: 4, stepSpacing: 84f, stepDelay: 0.052f, scale: 2.35f);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayDivebombImpactVfx failed: {ex.Message}");
		}
	}

	public static void PlayJawResetSfx()
	{
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BONE_BREAK_1, 0.68f, 0.95f, 60);
	}

	public static async Task PlayFireplaceIgniteWispAsync(Vector2 bossCenter, Vector2 firePos, int orderIndex)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? fireTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
			SpawnMiniPentagram(firePos + new Vector2(0f, 10f), 1.85f);
			if (parent != null && fireTex != null)
			{
				Sprite2D wisp = CreatePixelSprite(parent, fireTex, bossCenter, 134, PurpleFireFrames[0]);
				wisp.Scale = new Vector2(1.45f, 1.45f);
				wisp.Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add };
				Tween tw = wisp.CreateTween();
				tw.TweenProperty(wisp, "global_position", firePos + new Vector2(0f, -18f), 0.11f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(wisp))
					{
						wisp.QueueFree();
					}
				}));
				await Task.Delay(115);
			}
			SpawnPurpleFireJet(firePos + new Vector2(0f, 10f), 1.85f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.60f, 0.94f + orderIndex * 0.065f, 35);
		}
		catch
		{
		}
	}

	public static void PlayBrimstoneChargeSwirl(Vector2 eyePos)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? swirlTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BRIMSTONE_SWIRL);
			Texture2D? ballTex = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_ball.png");
			if (parent == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HERETIC_CHARGE, 0.72f, 1.0f, 50);
			ShaderMaterial purpleMat = CreatePurpleBrimstoneMaterial();

			// Official Brimstone spinning vortex + boiling charge orb (exact BrimstoneCard.cs style, purple-remapped!)
			if (swirlTex != null)
			{
				Sprite2D vortex = CreatePixelSprite(parent, swirlTex, eyePos, 132, BrimstoneSwirlVortexRect);
				vortex.Material = purpleMat;
				vortex.Scale = new Vector2(1.9f, 1.9f);
				vortex.Modulate = new Color(1f, 1f, 1f, 0.85f);
				Tween vt = vortex.CreateTween().SetParallel();
				vt.TweenProperty(vortex, "rotation", -MathF.PI * 3.5f, 0.78f);
				vt.TweenProperty(vortex, "scale", new Vector2(0.85f, 0.85f), 0.78f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				vt.TweenProperty(vortex, "modulate:a", 0f, 0.16f).SetDelay(0.64f);
				vt.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(vortex))
					{
						vortex.QueueFree();
					}
				})).SetDelay(0.80f);
			}

			if (ballTex != null)
			{
				Sprite2D ball = CreatePixelSprite(parent, ballTex, eyePos, 134, BrimstoneBallIdleFrames[0]);
				ball.Material = purpleMat;
				ball.Scale = new Vector2(1.2f, 1.2f);
				Tween bt = ball.CreateTween();
				for (int i = 0; i < 18; i++)
				{
					Rect2 r = BrimstoneBallIdleFrames[i % BrimstoneBallIdleFrames.Length];
					float sc = Mathf.Lerp(1.15f, 2.05f, i / 17f);
					bt.TweenCallback(Callable.From(() =>
					{
						if (GodotObject.IsInstanceValid(ball))
						{
							ball.RegionRect = r;
							ball.Scale = Vector2.One * sc;
						}
					}));
					bt.TweenInterval(0.044);
				}
				bt.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(ball))
					{
						ball.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayBrimstoneChargeSwirl failed: {ex.Message}");
		}
	}

	private static ChainSegmentVisual BuildOfficialBrimstoneSegment(
		Node2D groupRoot,
		Vector2 startGlobal,
		Vector2 endGlobal,
		float pixelScale,
		Texture2D? laserTex,
		Texture2D? impactTex,
		ShaderMaterial purpleMat,
		bool emitSpray)
	{
		Vector2 startLocal = groupRoot.ToLocal(startGlobal);
		Vector2 endLocal = groupRoot.ToLocal(endGlobal);
		Vector2 delta = endLocal - startLocal;
		float length = Math.Max(48f, delta.Length());
		float angle = delta.Angle();

		Node2D segRoot = new()
		{
			Position = startLocal,
			Rotation = angle
		};
		groupRoot.AddChild(segRoot);

		List<Sprite2D> bodySegments = [];
		float segmentStep = 64f * pixelScale - 2f;
		if (laserTex != null)
		{
			int segCount = Math.Max(1, (int)Math.Ceiling(length / segmentStep));
			for (int s = 0; s < segCount; s++)
			{
				float centerX = (s + 0.5f) * segmentStep;
				float remaining = length - s * segmentStep;
				float scaleY = pixelScale;
				if (remaining < segmentStep)
				{
					scaleY = Math.Max(0.25f, remaining / 64f);
					centerX = s * segmentStep + remaining * 0.5f;
				}
				Sprite2D seg = new()
				{
					Texture = laserTex,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					RegionEnabled = true,
					RegionRect = BrimstoneBodyFrames[s % 4],
					Centered = true,
					Position = new Vector2(centerX, 0f),
					Rotation = -MathF.PI * 0.5f,
					Scale = new Vector2(pixelScale, scaleY),
					Material = purpleMat
				};
				segRoot.AddChild(seg);
				bodySegments.Add(seg);
			}
		}

		Sprite2D? cap = null;
		if (laserTex != null)
		{
			cap = new()
			{
				Texture = laserTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = BrimstoneCapFrames[0],
				Centered = true,
				Position = new Vector2(-(16f * pixelScale) + 2f, 0f),
				Rotation = -MathF.PI * 0.5f,
				Scale = Vector2.One * pixelScale,
				Material = purpleMat
			};
			segRoot.AddChild(cap);
		}

		Sprite2D? endImpact = null;
		if (impactTex != null)
		{
			endImpact = new()
			{
				Texture = impactTex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				RegionEnabled = true,
				RegionRect = BrimstoneImpactFrames[0],
				Centered = true,
				Position = new Vector2(length + 8f, 0f),
				Rotation = -MathF.PI * 0.5f,
				Scale = Vector2.One * (pixelScale * 1.15f),
				Material = purpleMat,
				ZIndex = 2
			};
			segRoot.AddChild(endImpact);
		}

		CpuParticles2D? spray = null;
		if (emitSpray)
		{
			spray = new()
			{
				Position = new Vector2(length, 0f),
				Amount = 32,
				Lifetime = 0.34,
				Direction = new Vector2(-0.45f, 0f),
				Spread = 155f,
				Gravity = new Vector2(0f, 360f),
				InitialVelocityMin = 180f,
				InitialVelocityMax = 520f,
				ScaleAmountMin = 4.5f,
				ScaleAmountMax = 9.5f,
				Color = new Color(0.76f, 0.22f, 1.0f, 0.96f),
				Emitting = true,
				ZIndex = 3
			};
			segRoot.AddChild(spray);
		}

		return new ChainSegmentVisual(segRoot, bodySegments, cap, endImpact, spray);
	}

	public static async Task PlayChainedPurpleBrimstoneAsync(Vector2 bossEyePos, IReadOnlyList<Vector2> litFirePositions, IReadOnlyList<Vector2> targetCenters)
	{
		if (!CanRender)
		{
			return;
		}
		Control? parent = GetContainer();
		if (parent == null)
		{
			return;
		}

		Texture2D? laserTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BRIMSTONE_LASER);
		Texture2D? impactTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BRIMSTONE_IMPACT);
		Texture2D? ballTex = EmbeddedAssetHelper.LoadTexture("vfx_brimstone_ball.png");
		ShaderMaterial purpleMat = CreatePurpleBrimstoneMaterial();

		SceneTree? tree = parent.GetTree();
		Node2D? laserGroupRoot = null;
		Action? animUpdate = null;

		try
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HERETIC_BRIMSTONE, 0.82f, 1.0f, 35);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HERETIC_BRIMSTONE_BIG, 0.68f, 1.08f, 35);
			Shake(ShakeStrength.Strong, ShakeDuration.Normal);

			laserGroupRoot = new Node2D
			{
				Name = "HereticOfficialPurpleBrimstoneGroup",
				ZIndex = 135
			};
			parent.AddChild(laserGroupRoot);
			laserGroupRoot.GlobalPosition = Vector2.Zero;

			// Burst ring at Heretic's eye (exact BrimstoneCard.cs BallDisappearFrames)
			Sprite2D? burstRing = null;
			if (ballTex != null)
			{
				burstRing = new Sprite2D
				{
					Texture = ballTex,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
					RegionEnabled = true,
					RegionRect = BrimstoneBallBurstFrames[0],
					Centered = true,
					Position = laserGroupRoot.ToLocal(bossEyePos),
					Scale = Vector2.One * 2.2f,
					Material = purpleMat,
					ZIndex = 4
				};
				laserGroupRoot.AddChild(burstRing);
			}

			List<Vector2> chain = [bossEyePos];
			foreach (Vector2 fp in litFirePositions)
			{
				chain.Add(fp + new Vector2(0f, -18f));
			}
			Vector2 primaryTarget = targetCenters.Count > 0 ? targetCenters[0] : bossEyePos + new Vector2(-620f, 100f);

			const float pixelScale = 2.85f;
			List<ChainSegmentVisual> activeSegments = [];
			int animFrame = 0;
			int burstStep = 0;
			ulong lastTickMs = 0UL;
			float thicknessMult = 1.15f;

			void StepBrimstone(bool force)
			{
				if (laserGroupRoot == null || !GodotObject.IsInstanceValid(laserGroupRoot))
				{
					return;
				}
				ulong now = Time.GetTicksMsec();
				if (!force && now - lastTickMs < 46UL)
				{
					return;
				}
				lastTickMs = now;
				animFrame++;

				float jitter = 0.94f + EmbeddedAssetHelper.NextVisualInt(100) / 100f * 0.12f;
				float curThick = pixelScale * thicknessMult * jitter;

				for (int idx = 0; idx < activeSegments.Count; idx++)
				{
					ChainSegmentVisual sv = activeSegments[idx];
					for (int s = 0; s < sv.BodySegments.Count; s++)
					{
						Sprite2D seg = sv.BodySegments[s];
						if (GodotObject.IsInstanceValid(seg))
						{
							seg.RegionRect = BrimstoneBodyFrames[(animFrame + s + idx) % 4];
							seg.Scale = new Vector2(curThick, seg.Scale.Y);
						}
					}
					if (sv.StartCap != null && GodotObject.IsInstanceValid(sv.StartCap))
					{
						sv.StartCap.RegionRect = BrimstoneCapFrames[(animFrame + idx) % 4];
						sv.StartCap.Scale = new Vector2(curThick, pixelScale);
					}
					if (sv.EndImpact != null && GodotObject.IsInstanceValid(sv.EndImpact))
					{
						sv.EndImpact.RegionRect = BrimstoneImpactFrames[(animFrame + idx) % 4];
						sv.EndImpact.Scale = Vector2.One * (curThick * 1.15f);
					}
				}

				if (burstRing != null && GodotObject.IsInstanceValid(burstRing))
				{
					if (burstStep < BrimstoneBallBurstFrames.Length)
					{
						burstRing.RegionRect = BrimstoneBallBurstFrames[burstStep];
						burstRing.Scale = Vector2.One * (2.2f + burstStep * 0.35f);
						burstStep++;
					}
					else
					{
						burstRing.Visible = false;
					}
				}
			}

			if (tree != null)
			{
				animUpdate = () => StepBrimstone(force: false);
				tree.ProcessFrame += animUpdate;
			}

			// Sequentially ignite each official boiling purple Brimstone segment fire-to-fire
			for (int i = 0; i < chain.Count - 1; i++)
			{
				ChainSegmentVisual seg = BuildOfficialBrimstoneSegment(
					laserGroupRoot, chain[i], chain[i + 1], pixelScale, laserTex, impactTex, purpleMat, emitSpray: false);
				activeSegments.Add(seg);
				StepBrimstone(force: true);
				await Task.Delay(58);
			}

			// Final chained blast from the last fireplace directly into the player(s)!
			Vector2 finalFrom = chain[^1];
			if (targetCenters.Count > 0)
			{
				foreach (Vector2 tc in targetCenters)
				{
					activeSegments.Add(BuildOfficialBrimstoneSegment(
						laserGroupRoot, finalFrom, tc, pixelScale * 1.08f, laserTex, impactTex, purpleMat, emitSpray: true));
				}
			}
			else
			{
				activeSegments.Add(BuildOfficialBrimstoneSegment(
					laserGroupRoot, finalFrom, primaryTarget, pixelScale * 1.08f, laserTex, impactTex, purpleMat, emitSpray: true));
			}
			StepBrimstone(force: true);

			// Hold boiling purple Brimstone beam
			await Task.Delay(480);

			// Synchronized 7-step official Brimstone taper & fade-out
			foreach (ChainSegmentVisual sv in activeSegments)
			{
				if (sv.Spray != null && GodotObject.IsInstanceValid(sv.Spray))
				{
					sv.Spray.Emitting = false;
				}
			}
			for (int step = 0; step < 7; step++)
			{
				thicknessMult = Math.Max(0.04f, 1.0f - (step + 1) / 7f);
				StepBrimstone(force: true);
				if (GodotObject.IsInstanceValid(laserGroupRoot))
				{
					laserGroupRoot.Modulate = new Color(1f, 1f, 1f, Math.Max(0.05f, thicknessMult * 1.15f));
				}
				await Task.Delay(26);
			}

			foreach (Vector2 fp in litFirePositions)
			{
				SpawnSmokePuff(fp + new Vector2(0f, -24f), 1.85f, new Vector2(0f, -45f), new Color(0.45f, 0.32f, 0.52f, 0.78f));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayChainedPurpleBrimstoneAsync failed: {ex.Message}");
		}
		finally
		{
			if (tree != null && animUpdate != null)
			{
				try { tree.ProcessFrame -= animUpdate; } catch { }
			}
			if (laserGroupRoot != null && GodotObject.IsInstanceValid(laserGroupRoot))
			{
				laserGroupRoot.QueueFree();
			}
		}
	}

	public static void PlayShadowChargeTelegraph(Vector2 edgeCenter, Vector2 targetCenter)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			if (parent == null)
			{
				return;
			}

			Line2D streak = new Line2D
			{
				Width = 14f,
				DefaultColor = new Color(0.76f, 0.22f, 1.0f, 0.42f),
				Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add },
				ZIndex = 112
			};
			parent.AddChild(streak);
			streak.Points = [streak.ToLocal(edgeCenter), streak.ToLocal(targetCenter)];
			Tween st = streak.CreateTween();
			st.TweenProperty(streak, "modulate:a", 0f, 0.22f);
			st.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(streak))
				{
					streak.QueueFree();
				}
			}));
			SpawnDarkSmokeTrail(edgeCenter, 2.5f);
		}
		catch
		{
		}
	}

	public static void SpawnChargeAfterimage(Vector2 bossCenter)
	{
		SpawnDarkSmokeTrail(bossCenter, 2.3f);
		SpawnSmokePuff(bossCenter + new Vector2(0f, 10f), 1.65f, null, new Color(0.40f, 0.16f, 0.54f, 0.65f));
	}

	public static void PlayShadowBiteVfx(Vector2 targetCenter)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? impTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_IMPACT);
			if (parent != null && impTex != null)
			{
				Color tint = new(0.92f, 0.38f, 1.0f, 0.96f);
				Sprite2D imp = CreatePixelSprite(parent, impTex, targetCenter, 134, ImpactFrames[0]);
				imp.Scale = new Vector2(2.75f, 2.75f);
				imp.Modulate = tint;
				PlayFrameSequence(imp, ImpactFrames, 0.036, fadeTail: true, baseColor: tint);
			}
			SpawnSmokePuff(targetCenter, 2.1f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.62f, 1.15f, 40);
			Shake(ShakeStrength.Medium, ShakeDuration.Short);
		}
		catch
		{
		}
	}

	public static async Task PlayDeathEyeAndCardinalFiresAsync(Vector2 bossCenter, Vector2 bossFloor)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			Control? parent = GetContainer();
			Texture2D? fireTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_FIRE_PURPLE);
			if (parent == null)
			{
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.80f, 0.80f, 50);
			Shake(ShakeStrength.Strong, ShakeDuration.Short);
			SpawnSmokePuff(bossCenter, 3.0f, new Vector2(0f, -40f));

			// Exact wiki: Heretic's fiery eye drops down and sends out lines of fire in the 4 cardinal directions!
			if (fireTex != null)
			{
				Sprite2D eye = CreatePixelSprite(parent, fireTex, bossCenter, 136, PurpleFireFrames[0]);
				eye.Scale = new Vector2(2.3f, 2.3f);
				Tween fall = eye.CreateTween();
				fall.TweenProperty(eye, "global_position", bossFloor + new Vector2(0f, -22f), 0.30f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				fall.TweenProperty(eye, "global_position:y", bossFloor.Y - 56f, 0.10f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				fall.TweenProperty(eye, "global_position:y", bossFloor.Y - 22f, 0.10f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				fall.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(eye))
					{
						eye.QueueFree();
					}
				}));
				await Task.Delay(510);
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FIRE_RUSH, 0.82f, 0.96f, 40);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.80f, 0.88f, 40);
			Shake(ShakeStrength.Strong, ShakeDuration.Normal);

			Vector2[] cardinals = [Vector2.Left, Vector2.Right, new(0f, -0.55f), new(0f, 0.55f)];
			foreach (Vector2 dir in cardinals)
			{
				SpawnPurpleFireLine(bossFloor, dir, steps: 5, stepSpacing: 86f, stepDelay: 0.055f, scale: 2.5f);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][HereticVfx] PlayDeathEyeAndCardinalFiresAsync failed: {ex.Message}");
		}
	}
}
