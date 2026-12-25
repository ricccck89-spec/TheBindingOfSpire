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
/// Full Binding of Isaac: Repentance combat VFX &amp; SFX presenter for Bumbino (916.000).
/// Uses authentic embedded Repentance spritesheets and WAV audio exclusively.
/// </summary>
internal static class BumbinoVfxHelper
{
	private static readonly string[] PunchWavs =
	[
		AudioClipIds.SFX_BUMBINO_PUNCH,
		AudioClipIds.SFX_BUMBINO_PUNCH_2,
		AudioClipIds.SFX_BUMBINO_PUNCH_3
	];

	private static readonly string[] WallWavs =
	[
		AudioClipIds.SFX_BUMBINO_WALL,
		AudioClipIds.SFX_BUMBINO_WALL_2
	];

	private static readonly string[] DizzyWavs =
	[
		AudioClipIds.SFX_BUMBINO_DIZZY,
		AudioClipIds.SFX_BUMBINO_DIZZY_2
	];

	private static readonly string[] StoneImpactWavs =
	[
		AudioClipIds.SFX_STONE_IMPACT_1,
		AudioClipIds.SFX_STONE_IMPACT_2
	];

	private static readonly string[] ExplosionWavs =
	[
		AudioClipIds.RELIC_EXPLOSION_1,
		AudioClipIds.RELIC_EXPLOSION_2,
		AudioClipIds.RELIC_EXPLOSION_3
	];

	// 1000.052_dust cloud.anm2 (208x104, 8 frames 52x52)
	private static readonly Rect2[] DustCloudFrames =
	[
		new(0, 0, 52, 52), new(52, 0, 52, 52), new(104, 0, 52, 52), new(156, 0, 52, 52),
		new(0, 52, 52, 52), new(52, 52, 52, 52), new(104, 52, 52, 52), new(156, 52, 52, 52)
	];

	// 1000.097_impact.anm2 Main (256x256, 6 frames 64x64)
	private static readonly Rect2[] ImpactFrames =
	[
		new(128, 64, 64, 64), new(192, 64, 64, 64), new(0, 128, 64, 64),
		new(64, 128, 64, 64), new(128, 128, 64, 64), new(192, 128, 64, 64)
	];

	// 1000.145_rock poof.anm2 (128x64, 7 frames 32x32)
	private static readonly Rect2[] RockPoofFrames =
	[
		new(0, 0, 32, 32), new(32, 0, 32, 32), new(64, 0, 32, 32), new(96, 0, 32, 32),
		new(0, 32, 32, 32), new(32, 32, 32, 32), new(64, 32, 32, 32)
	];

	// effect_062_groundbreakcaves.png (96x96, 4 frames 48x48, pivot 24,32)
	private static readonly Rect2[] GroundBreakFrames =
	[
		new(0, 0, 48, 48), new(48, 0, 48, 48), new(0, 48, 48, 48), new(48, 48, 48, 48)
	];

	// 1000.149_groundbreak_big.anm2 (128x128, 4 frames 64x64)
	private static readonly Rect2[] GroundBreakBigFrames =
	[
		new(0, 0, 64, 64), new(64, 0, 64, 64), new(0, 64, 64, 64), new(64, 64, 64, 64)
	];

	// 1000.001_bomb explosion.anm2 (384x384, 12+1 frames 96x96)
	private static readonly Rect2[] ExplosionFrames =
	[
		new(0, 0, 96, 96), new(96, 0, 96, 96), new(192, 0, 96, 96), new(288, 0, 96, 96),
		new(0, 96, 96, 96), new(96, 96, 96, 96), new(192, 96, 96, 96), new(288, 96, 96, 96),
		new(0, 192, 96, 96), new(96, 192, 96, 96), new(192, 192, 96, 96), new(288, 192, 96, 96)
	];

	// 1000.034_fart.anm2 (384x384, 13 frames 96x96)
	private static readonly Rect2[] FartFrames =
	[
		new(0, 0, 96, 96), new(96, 0, 96, 96), new(192, 0, 96, 96), new(288, 0, 96, 96),
		new(0, 96, 96, 96), new(96, 96, 96, 96), new(192, 96, 96, 96), new(288, 96, 96, 96),
		new(0, 192, 96, 96), new(96, 192, 96, 96), new(192, 192, 96, 96), new(288, 192, 96, 96),
		new(0, 288, 96, 96)
	];

	// bomb_spark.png (128x64, 8 frames 32x32)
	private static readonly Rect2[] BombSparkFrames =
	[
		new(0, 0, 32, 32), new(32, 0, 32, 32), new(64, 0, 32, 32), new(96, 0, 32, 32),
		new(0, 32, 32, 32), new(32, 32, 32, 32), new(64, 32, 32, 32), new(96, 32, 32, 32)
	];

	// 002.020_coin tear.anm2 (192x192, 6 frames 32x32)
	private static readonly Rect2[] CoinFrames =
	[
		new(0, 0, 32, 32), new(32, 0, 32, 32), new(64, 0, 32, 32),
		new(96, 0, 32, 32), new(128, 0, 32, 32), new(160, 0, 32, 32)
	];

	// 1000.002_blood explosion.anm2 Poof (1024x512, 8 frames 64x64)
	private static readonly Rect2[] BloodExplosionFrames =
	[
		new(320, 0, 64, 64), new(384, 0, 64, 64), new(448, 0, 64, 64), new(512, 0, 64, 64),
		new(320, 64, 64, 64), new(384, 64, 64, 64), new(448, 64, 64, 64), new(512, 64, 64, 64)
	];

	// 1000.015_poof01.anm2 (256x256, 4x4 grid 64x64)
	private static readonly Rect2[] Poof01Frames =
	[
		new(0, 0, 64, 64), new(64, 0, 64, 64), new(128, 0, 64, 64), new(192, 0, 64, 64),
		new(0, 64, 64, 64), new(64, 64, 64, 64), new(128, 64, 64, 64), new(192, 64, 64, 64)
	];

	// Exact Butt Bomb frame inside Pickup_016_Bomb.png (192x256)
	private static readonly Rect2 ButtBombRegion = new(96f, 64f, 32f, 32f);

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

	private static void PlayFrameSequence(Sprite2D spr, Rect2[] frames, double frameSec, bool fadeTail = true, Color? baseColor = null, bool autoFree = true)
	{
		Color c = baseColor ?? spr.Modulate;
		Tween tw = spr.CreateTween();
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
		if (autoFree)
		{
			tw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(spr))
				{
					spr.QueueFree();
				}
			}));
		}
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

	private static void PlayVariant(string[] wavs, float volume = 0.72f, float pitchMin = 0.94f, float pitchMax = 1.06f, int dedupMs = 40)
	{
		string wav = wavs[EmbeddedAssetHelper.NextVisualInt(wavs.Length)];
		float pitch = pitchMin + (EmbeddedAssetHelper.NextVisualInt(100) / 100f) * (pitchMax - pitchMin);
		RelicPresentationHelper.PlayEmbeddedSfx(wav, volume, pitch, dedupMs);
	}

	public static void PlayPunchSfx() => PlayVariant(PunchWavs, 0.78f, 0.92f, 1.08f, 30);
	public static void PlayGrowlSfx() => RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BUMBINO_GROWL, 0.68f, 0.96f, 80);
	public static void PlayDizzySfx() => PlayVariant(DizzyWavs, 0.70f, 0.95f, 1.05f, 80);
	public static void PlaySnapOutSfx() => RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BUMBINO_SNAP_OUT, 0.72f, 1.0f, 80);

	public static void SpawnDustPuff(Vector2 globalPos, float scale = 2.0f, Vector2? drift = null, Color? tint = null)
	{
		try
		{
			Control? parent = GetContainer();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_DUST_CLOUD);
			if (parent == null || tex == null)
			{
				return;
			}

			Color col = tint ?? new Color(0.92f, 0.88f, 0.78f, 0.88f);
			Sprite2D spr = CreatePixelSprite(parent, tex, globalPos, 54, DustCloudFrames[0]);
			spr.Scale = Vector2.One * scale;
			spr.Modulate = col;
			spr.Rotation = (EmbeddedAssetHelper.NextVisualInt(360) * MathF.PI) / 180f;

			PlayFrameSequence(spr, DustCloudFrames, 0.042, fadeTail: true, baseColor: col);
			if (drift.HasValue)
			{
				Tween mt = spr.CreateTween().SetParallel();
				mt.TweenProperty(spr, "global_position", globalPos + drift.Value, 0.34f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				mt.TweenProperty(spr, "scale", Vector2.One * (scale * 1.28f), 0.34f);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] SpawnDustPuff failed: {ex.Message}");
		}
	}

	public static void SpawnChargeDustTrail(Vector2 floorPos)
	{
		SpawnDustPuff(floorPos + new Vector2(18f, -12f), 2.3f, new Vector2(65f, -24f), new Color(0.88f, 0.82f, 0.70f, 0.90f));
		SpawnRubbleChunks(floorPos + new Vector2(10f, -10f), 2, 130f, -140f);
	}

	public static void SpawnImpactBurst(Vector2 globalPos, float scale = 2.4f, Color? tint = null)
	{
		try
		{
			Control? parent = GetContainer();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_IMPACT);
			if (parent == null || tex == null)
			{
				return;
			}

			Color col = tint ?? new Color(1f, 0.95f, 0.82f, 0.98f);
			Sprite2D spr = CreatePixelSprite(parent, tex, globalPos, 132, ImpactFrames[0]);
			spr.Scale = Vector2.One * scale;
			spr.Modulate = col;
			spr.Rotation = (EmbeddedAssetHelper.NextVisualInt(360) * MathF.PI) / 180f;
			PlayFrameSequence(spr, ImpactFrames, 0.036, fadeTail: true, baseColor: col);
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] SpawnImpactBurst failed: {ex.Message}");
		}
	}

	public static void SpawnRockPoof(Vector2 globalPos, float scale = 2.2f)
	{
		try
		{
			Control? parent = GetContainer();
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BUMBINO_ROCK_POOF);
			if (parent == null || tex == null)
			{
				return;
			}

			Sprite2D spr = CreatePixelSprite(parent, tex, globalPos, 128, RockPoofFrames[0]);
			spr.Scale = Vector2.One * scale;
			PlayFrameSequence(spr, RockPoofFrames, 0.038, fadeTail: true);
		}
		catch
		{
		}
	}

	private static void SpawnRubbleChunks(Vector2 origin, int count, float speedX, float liftY)
	{
		Control? parent = GetContainer();
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BUMBINO_ROCK_PARTICLES);
		if (parent == null || tex == null)
		{
			return;
		}

		for (int i = 0; i < count; i++)
		{
			int col = EmbeddedAssetHelper.NextVisualInt(7);
			int row = EmbeddedAssetHelper.NextVisualInt(2);
			Sprite2D chunk = CreatePixelSprite(parent, tex, origin, 122, new Rect2(col * 32, row * 32, 32, 32));
			float s = 1.4f + EmbeddedAssetHelper.NextVisualInt(90) / 100f;
			chunk.Scale = Vector2.One * s;

			float vx = ((EmbeddedAssetHelper.NextVisualInt(200) - 100) / 100f) * speedX;
			float peakY = liftY * (0.65f + EmbeddedAssetHelper.NextVisualInt(70) / 100f);
			Vector2 mid = origin + new Vector2(vx * 0.5f, peakY);
			Vector2 end = origin + new Vector2(vx, EmbeddedAssetHelper.NextVisualInt(45) - 10f);
			float rot = ((EmbeddedAssetHelper.NextVisualInt(2) == 0 ? -1f : 1f) * (MathF.PI * 2.2f + EmbeddedAssetHelper.NextVisualInt(150) / 100f));

			Tween t = chunk.CreateTween();
			t.TweenProperty(chunk, "global_position", mid, 0.20f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			t.Parallel().TweenProperty(chunk, "rotation", rot * 0.5f, 0.20f);
			t.TweenProperty(chunk, "global_position", end, 0.22f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			t.Parallel().TweenProperty(chunk, "rotation", rot, 0.22f);
			t.TweenProperty(chunk, "modulate:a", 0f, 0.20f);
			t.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(chunk))
				{
					chunk.QueueFree();
				}
			}));
		}
	}

	private static void SpawnGroundBreakCell(Vector2 floorPos, bool big, float scale)
	{
		Control? parent = GetContainer();
		string key = big ? AudioClipIds.VFX_BUMBINO_GROUNDBREAK_BIG : AudioClipIds.VFX_BUMBINO_GROUNDBREAK;
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(key);
		if (parent == null || tex == null)
		{
			return;
		}

		Rect2[] frames = big ? GroundBreakBigFrames : GroundBreakFrames;
		Sprite2D spr = CreatePixelSprite(parent, tex, floorPos, 56, frames[0], centered: false);
		spr.Offset = big ? new Vector2(-32f, -46f) : new Vector2(-24f, -34f);
		spr.Scale = new Vector2(scale * 0.78f, scale * 1.24f);

		Tween anim = spr.CreateTween();
		for (int i = 0; i < frames.Length; i++)
		{
			Rect2 r = frames[i];
			anim.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(spr))
				{
					spr.RegionRect = r;
				}
			}));
			anim.TweenInterval(i == frames.Length - 1 ? 0.26 : 0.045);
		}
		anim.TweenProperty(spr, "modulate:a", 0f, 0.22f);
		anim.TweenCallback(Callable.From(() =>
		{
			if (GodotObject.IsInstanceValid(spr))
			{
				spr.QueueFree();
			}
		}));

		Tween sq = spr.CreateTween();
		sq.TweenProperty(spr, "scale", new Vector2(scale * 1.1f, scale * 0.9f), 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
		sq.TweenProperty(spr, "scale", Vector2.One * scale, 0.08f);
	}

	private static void LaunchRockProjectile(Vector2 start, Vector2 floorStart, Vector2 end, Vector2 floorEnd, float apexHeight, float flightSec, float scale)
	{
		Control? parent = GetContainer();
		Texture2D? rockTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BUMBINO_ROCK_TEAR);
		if (parent == null || rockTex == null)
		{
			return;
		}

		int variant = EmbeddedAssetHelper.NextVisualInt(7);
		Rect2 frame0 = new(variant * 32, 0, 32, 32);
		Rect2 frame1 = new(variant * 32, 32, 32, 32);

		Sprite2D? shadow = null;
		Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);
		if (shadowTex != null)
		{
			shadow = CreatePixelSprite(parent, shadowTex, floorStart, 45);
			shadow.Scale = new Vector2(scale * 0.26f, scale * 0.22f);
			shadow.Modulate = new Color(0f, 0f, 0f, 0.42f);
			Tween shTw = shadow.CreateTween();
			shTw.TweenProperty(shadow, "global_position", floorEnd, flightSec).SetTrans(Tween.TransitionType.Linear);
			shTw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(shadow))
				{
					shadow.QueueFree();
				}
			}));
		}

		Sprite2D rock = CreatePixelSprite(parent, rockTex, start, 126, frame0);
		rock.Scale = Vector2.One * scale;

		// Rapid rock frame flicker + spin while arcing
		float rotDir = EmbeddedAssetHelper.NextVisualInt(2) == 0 ? 1f : -1f;
		int steps = Math.Max(4, (int)(flightSec / 0.05f));
		Tween animTw = rock.CreateTween();
		for (int i = 0; i < steps; i++)
		{
			Rect2 r = (i % 2 == 0) ? frame0 : frame1;
			animTw.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(rock))
				{
					rock.RegionRect = r;
				}
			}));
			animTw.TweenInterval(flightSec / steps);
		}

		Vector2 mid = (start + end) * 0.5f + new Vector2(0f, -apexHeight);
		Tween moveTw = rock.CreateTween();
		moveTw.TweenMethod(Callable.From<float>(u =>
		{
			if (!GodotObject.IsInstanceValid(rock))
			{
				return;
			}
			// Quadratic Bezier arc
			float inv = 1f - u;
			rock.GlobalPosition = inv * inv * start + 2f * inv * u * mid + u * u * end;
			rock.Rotation = rotDir * u * MathF.PI * 3.0f;
		}), 0f, 1f, flightSec);
		moveTw.TweenCallback(Callable.From(() =>
		{
			Vector2 hitPos = GodotObject.IsInstanceValid(rock) ? rock.GlobalPosition : end;
			if (GodotObject.IsInstanceValid(rock))
			{
				rock.QueueFree();
			}
			SpawnRockPoof(hitPos, scale * 0.95f);
			SpawnRubbleChunks(hitPos, 3, 95f, -95f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_STONE_IMPACT_SMALL, 0.36f, 0.9f + EmbeddedAssetHelper.NextVisualInt(25) / 100f, 45);
		}));
	}

	private static void SpawnSpinningCoinsSteal(Vector2 fromPos, Vector2 bossPos, int count)
	{
		Control? parent = GetContainer();
		Texture2D? coinTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_COIN_TEAR);
		Texture2D? goldTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_GOLD_PARTICLE);
		if (parent == null || coinTex == null || count <= 0)
		{
			return;
		}

		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.62f, 1.05f, 60);
		int visualCount = Math.Min(count, 6);
		for (int i = 0; i < visualCount; i++)
		{
			float delay = i * 0.045f;
			Sprite2D coin = CreatePixelSprite(parent, coinTex, fromPos, 134, CoinFrames[i % CoinFrames.Length]);
			coin.Scale = new Vector2(1.85f, 1.85f);

			// Spin frames continuously
			Tween spinTw = coin.CreateTween();
			for (int k = 0; k < 18; k++)
			{
				Rect2 r = CoinFrames[(i + k) % CoinFrames.Length];
				spinTw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(coin))
					{
						coin.RegionRect = r;
					}
				}));
				spinTw.TweenInterval(0.05);
			}

			Vector2 scatter = fromPos + new Vector2(EmbeddedAssetHelper.NextVisualInt(140) - 40f, 45f + EmbeddedAssetHelper.NextVisualInt(35));
			Vector2 popMid = new Vector2((fromPos.X + scatter.X) * 0.5f, fromPos.Y - 95f - EmbeddedAssetHelper.NextVisualInt(45));
			Vector2 bounceMid = new Vector2(scatter.X, scatter.Y - 28f);

			Tween move = coin.CreateTween();
			move.TweenInterval(delay);
			move.TweenProperty(coin, "global_position", popMid, 0.16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			move.TweenProperty(coin, "global_position", scatter, 0.16f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			move.TweenProperty(coin, "global_position", bounceMid, 0.09f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			move.TweenProperty(coin, "global_position", scatter, 0.09f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
			move.TweenInterval(0.08f);
			// Magnetize into Bumbino's greedy belly!
			move.TweenProperty(coin, "global_position", bossPos, 0.24f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.In);
			move.Parallel().TweenProperty(coin, "scale", new Vector2(0.8f, 0.8f), 0.24f);
			move.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(coin))
				{
					coin.QueueFree();
				}
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PENNY_PICKUP, 0.52f, 1.0f + EmbeddedAssetHelper.NextVisualInt(20) / 100f, 55);
				if (goldTex != null && GodotObject.IsInstanceValid(parent))
				{
					Sprite2D spark = CreatePixelSprite(parent, goldTex, bossPos + new Vector2(EmbeddedAssetHelper.NextVisualInt(40) - 20f, EmbeddedAssetHelper.NextVisualInt(40) - 20f), 136);
					spark.Scale = new Vector2(1.9f, 1.9f);
					Tween st = spark.CreateTween().SetParallel();
					st.TweenProperty(spark, "global_position:y", spark.GlobalPosition.Y - 45f, 0.26f);
					st.TweenProperty(spark, "modulate:a", 0f, 0.26f);
					st.TweenCallback(Callable.From(() =>
					{
						if (GodotObject.IsInstanceValid(spark))
						{
							spark.QueueFree();
						}
					}));
				}
			}));
		}
	}

	public static void PlaySwipeHitVfx(Vector2 bossCenter, Vector2 targetCenter, bool mirrored, int coinsKnocked)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			PlayPunchSfx();
			Shake(ShakeStrength.Weak, ShakeDuration.Short);
			SpawnImpactBurst(targetCenter, 2.5f);
			Vector2 gustDir = mirrored ? new Vector2(1f, 0f) : new Vector2(-1f, 0f);
			for (int i = 0; i < 4; i++)
			{
				Vector2 offset = new Vector2((i - 1.5f) * 28f, (i % 2 == 0 ? -24f : 24f));
				SpawnDustPuff(targetCenter + offset, 1.8f + i * 0.16f, gustDir * (90f + i * 22f) + new Vector2(0f, -15f));
			}
			SpawnRubbleChunks(targetCenter, 5, 130f, -110f);
			if (coinsKnocked > 0)
			{
				SpawnSpinningCoinsSteal(targetCenter, bossCenter, coinsKnocked);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlaySwipeHitVfx failed: {ex.Message}");
		}
	}

	public static async Task PlayGroundSlamVfxAsync(Vector2 slamFloorPos, IReadOnlyList<Vector2> targetCenters)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			PlayVariant(StoneImpactWavs, 0.86f, 0.88f, 1.02f, 30);
			Shake(ShakeStrength.Strong, ShakeDuration.Short);

			// Center big ground eruption + radial dust ring + flying rubble
			SpawnGroundBreakCell(slamFloorPos, big: true, scale: 3.2f);
			SpawnRubbleChunks(slamFloorPos + new Vector2(0f, -20f), 10, 195f, -190f);
			for (int i = 0; i < 8; i++)
			{
				float ang = i * MathF.PI * 0.25f;
				Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang) * 0.45f);
				SpawnDustPuff(slamFloorPos + dir * 28f, 2.25f, dir * 135f);
			}

			// 8 Radial rock projectiles (exact wiki: "releasing 8 rock projectiles in all directions")
			Vector2 launchOrigin = slamFloorPos + new Vector2(0f, -40f);
			Vector2 primaryTarget = targetCenters.Count > 0 ? targetCenters[0] : slamFloorPos + new Vector2(-420f, -85f);
			for (int i = 0; i < 8; i++)
			{
				float ang = i * MathF.PI * 0.25f;
				Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
				bool aimedAtPlayer = i == 4 && targetCenters.Count > 0;
				Vector2 end = aimedAtPlayer
					? primaryTarget
					: launchOrigin + new Vector2(dir.X * 420f, dir.Y * 185f);
				Vector2 floorEnd = new Vector2(end.X, slamFloorPos.Y + dir.Y * 115f);
				LaunchRockProjectile(launchOrigin, slamFloorPos, end, floorEnd, apexHeight: aimedAtPlayer ? 175f : 120f, flightSec: 0.42f + (i % 2) * 0.06f, scale: 2.3f);
			}

			// 4 Diagonal rock waves / crackwaves (exact wiki: "as well as 4 rock waves diagonally")
			Vector2[] diagDirs =
			[
				new Vector2(-0.92f, -0.32f).Normalized(), // NW toward player upper
				new Vector2(-0.92f, 0.28f).Normalized(),  // SW toward player lower
				new Vector2(0.86f, -0.30f).Normalized(),  // NE
				new Vector2(0.86f, 0.26f).Normalized()    // SE
			];
			const int steps = 6;
			for (int s = 1; s <= steps; s++)
			{
				float dist = s * 78f;
				foreach (Vector2 dir in diagDirs)
				{
					Vector2 cellPos = slamFloorPos + dir * dist;
					float sc = 2.4f + (s % 2) * 0.35f;
					SpawnGroundBreakCell(cellPos, big: false, scale: sc);
					if (s % 2 == 1)
					{
						SpawnDustPuff(cellPos + new Vector2(0f, -18f), 1.45f, dir * 32f + new Vector2(0f, -20f));
						SpawnRubbleChunks(cellPos + new Vector2(0f, -14f), 1, 65f, -90f);
					}
				}
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_STONE_IMPACT_SMALL, 0.32f, 0.88f + s * 0.04f, 40);
				await Task.Delay(55);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlayGroundSlamVfxAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayButtBombVfxAsync(Vector2 bossCenter, Vector2 targetCenter, Vector2 targetFloor)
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

			Texture2D? bombTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOMB);
			Texture2D? sparkTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOMB_SPARK);
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);

			Vector2 landPos = targetFloor + new Vector2(46f, -38f);
			Sprite2D? shadow = null;
			if (shadowTex != null)
			{
				shadow = CreatePixelSprite(parent, shadowTex, new Vector2(bossCenter.X, targetFloor.Y), 46);
				shadow.Scale = new Vector2(0.75f, 0.65f);
				shadow.Modulate = new Color(0f, 0f, 0f, 0.45f);
			}

			Sprite2D? bomb = null;
			if (bombTex != null)
			{
				bomb = CreatePixelSprite(parent, bombTex, bossCenter, 134, ButtBombRegion);
				bomb.Scale = new Vector2(2.8f, 2.8f);

				// Attach animated fuse spark right on the Butt Bomb wick
				if (sparkTex != null)
				{
					Sprite2D spark = new Sprite2D
					{
						Texture = sparkTex,
						TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
						RegionEnabled = true,
						RegionRect = BombSparkFrames[0],
						Position = new Vector2(2f, -15f),
						Scale = new Vector2(0.85f, 0.85f),
						ZIndex = 1
					};
					bomb.AddChild(spark);
					Tween spTw = spark.CreateTween().SetLoops();
					for (int i = 0; i < BombSparkFrames.Length; i++)
					{
						Rect2 r = BombSparkFrames[i];
						spTw.TweenCallback(Callable.From(() =>
						{
							if (GodotObject.IsInstanceValid(spark))
							{
								spark.RegionRect = r;
							}
						}));
						spTw.TweenInterval(0.04);
					}
				}

				// True parabolic throw from Bumbino's rear to target floor + 1 bounce
				Vector2 mid = (bossCenter + landPos) * 0.5f + new Vector2(0f, -210f);
				Tween arc = bomb.CreateTween();
				arc.TweenMethod(Callable.From<float>(u =>
				{
					if (!GodotObject.IsInstanceValid(bomb))
					{
						return;
					}
					float inv = 1f - u;
					bomb.GlobalPosition = inv * inv * bossCenter + 2f * inv * u * mid + u * u * landPos;
					bomb.Rotation = u * MathF.PI * 2.0f;
					if (shadow != null && GodotObject.IsInstanceValid(shadow))
					{
						shadow.GlobalPosition = new Vector2(Mathf.Lerp(bossCenter.X, landPos.X, u), targetFloor.Y - 4f);
					}
				}), 0f, 1f, 0.36f);
				// Small bounce upon landing
				arc.TweenProperty(bomb, "global_position:y", landPos.Y - 26f, 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				arc.Parallel().TweenProperty(bomb, "rotation", MathF.PI * 2.15f, 0.08f);
				arc.TweenProperty(bomb, "global_position:y", landPos.Y, 0.08f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
				arc.Parallel().TweenProperty(bomb, "scale", new Vector2(3.15f, 2.45f), 0.05f);
				arc.TweenProperty(bomb, "scale", new Vector2(2.85f, 2.85f), 0.06f);

				await Task.Delay(520);

				// Fuse sizzle + classic accelerating Isaac red/white flash & swell
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.72f, 1.25f, 40);
				if (GodotObject.IsInstanceValid(bomb))
				{
					Color hotRed = new(2.3f, 0.45f, 0.35f, 1f);
					Color hotWhite = new(2.4f, 2.0f, 1.4f, 1f);
					Tween fuse = bomb.CreateTween();
					fuse.TweenProperty(bomb, "modulate", hotRed, 0.09);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(3.15f, 2.65f), 0.09);
					fuse.TweenProperty(bomb, "modulate", Colors.White, 0.09);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(2.9f, 2.9f), 0.09);
					fuse.TweenProperty(bomb, "modulate", hotRed, 0.07);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(3.3f, 2.8f), 0.07);
					fuse.TweenProperty(bomb, "modulate", hotWhite, 0.07);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(3.1f, 3.1f), 0.07);
					fuse.TweenProperty(bomb, "modulate", hotRed, 0.055);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(3.55f, 3.05f), 0.055);
					fuse.TweenProperty(bomb, "modulate", hotWhite, 0.055);
					fuse.Parallel().TweenProperty(bomb, "scale", new Vector2(3.7f, 3.45f), 0.055);
				}
				await Task.Delay(440);

				if (GodotObject.IsInstanceValid(bomb))
				{
					bomb.QueueFree();
				}
			}

			if (shadow != null && GodotObject.IsInstanceValid(shadow))
			{
				shadow.QueueFree();
			}

			// DETONATION: explosion + butt fart cloud + expanding fart ring + scorch crater + rubble!
			PlayVariant(ExplosionWavs, 0.84f, 0.96f, 1.08f, 35);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.PILL_FART_MEGA, 0.78f, 1.02f, 40);
			Shake(ShakeStrength.Strong, ShakeDuration.Normal);

			// Scorch crater lingering on the floor
			Texture2D? craterTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BOMB_CRATER);
			if (craterTex != null)
			{
				Sprite2D crater = CreatePixelSprite(parent, craterTex, targetFloor + new Vector2(20f, -6f), 38, new Rect2(0, 0, 96, 64));
				crater.Scale = new Vector2(3.1f, 2.6f);
				crater.Modulate = new Color(1f, 1f, 1f, 0.82f);
				Tween ct = crater.CreateTween();
				ct.TweenInterval(3.2);
				ct.TweenProperty(crater, "modulate:a", 0f, 0.75);
				ct.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(crater))
					{
						crater.QueueFree();
					}
				}));
			}

			// Expanding toxic fart shockwave ring
			Texture2D? ringTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_FART_RING);
			if (ringTex != null)
			{
				Sprite2D ring = CreatePixelSprite(parent, ringTex, targetCenter, 127);
				ring.Scale = new Vector2(1.2f, 1.2f);
				ring.Modulate = new Color(0.80f, 0.95f, 0.38f, 0.86f);
				Tween rt = ring.CreateTween().SetParallel();
				rt.TweenProperty(ring, "scale", new Vector2(5.2f, 3.8f), 0.42f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				rt.TweenProperty(ring, "modulate:a", 0f, 0.42f);
				rt.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(ring))
					{
						ring.QueueFree();
					}
				}));
			}

			// Full 13-frame animated Isaac fart cloud tinted yellow-green
			Texture2D? fartTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_FART);
			if (fartTex != null)
			{
				Color fartTint = new(0.76f, 0.92f, 0.38f, 0.92f);
				Sprite2D fart = CreatePixelSprite(parent, fartTex, targetCenter, 129, FartFrames[0]);
				fart.Scale = new Vector2(3.4f, 3.4f);
				fart.Modulate = fartTint;
				PlayFrameSequence(fart, FartFrames, 2.0 / 30.0, fadeTail: true, baseColor: fartTint);
			}

			// Full 12-frame animated Isaac bomb explosion
			Texture2D? expTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_EXPLOSION);
			if (expTex != null)
			{
				Sprite2D exp = CreatePixelSprite(parent, expTex, targetCenter + new Vector2(16f, -10f), 133, ExplosionFrames[0]);
				exp.Scale = new Vector2(3.2f, 3.2f);
				PlayFrameSequence(exp, ExplosionFrames, 1.0 / 30.0, fadeTail: true);
			}

			SpawnRubbleChunks(targetCenter, 8, 175f, -165f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlayButtBombVfxAsync failed: {ex.Message}");
		}
	}

	public static async Task PlayWallImpactAndFallingRocksAsync(Vector2 impactFloorPos, IReadOnlyList<Vector2> targetCenters)
	{
		if (!CanRender)
		{
			return;
		}
		try
		{
			PlayVariant(WallWavs, 0.88f, 0.94f, 1.04f, 30);
			PlayVariant(StoneImpactWavs, 0.78f, 0.86f, 1.0f, 30);
			Shake(ShakeStrength.Strong, ShakeDuration.Normal);

			SpawnImpactBurst(impactFloorPos + new Vector2(-40f, -90f), 3.1f);
			SpawnGroundBreakCell(impactFloorPos, big: true, scale: 3.1f);
			SpawnRubbleChunks(impactFloorPos + new Vector2(-30f, -70f), 10, 210f, -180f);
			for (int i = 0; i < 6; i++)
			{
				float ang = i * (MathF.PI / 3f);
				SpawnDustPuff(impactFloorPos + new Vector2(MathF.Cos(ang) * 40f, -40f + MathF.Sin(ang) * 28f), 2.3f, new Vector2(MathF.Cos(ang) * 140f, -20f));
			}

			// Opposite-direction cluster of 9 rock projectiles bursting rightward away from the wall impact
			Vector2 clusterOrigin = impactFloorPos + new Vector2(0f, -80f);
			for (int i = 0; i < 9; i++)
			{
				float ang = -0.75f + (i / 8f) * 1.5f;
				float dist = 260f + EmbeddedAssetHelper.NextVisualInt(240);
				Vector2 end = clusterOrigin + new Vector2(MathF.Cos(ang) * dist, MathF.Sin(ang) * dist * 0.45f + 50f);
				LaunchRockProjectile(clusterOrigin, impactFloorPos, end, new Vector2(end.X, impactFloorPos.Y), apexHeight: 110f + EmbeddedAssetHelper.NextVisualInt(90), flightSec: 0.36f + EmbeddedAssetHelper.NextVisualInt(16) / 100f, scale: 2.15f);
			}

			// 6 Ceiling Falling Rocks (exact wiki: "causes rock projectiles to fall from the ceiling")
			Control? parent = GetContainer();
			Texture2D? rockTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_BUMBINO_ROCK_TEAR);
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);
			if (parent == null || rockTex == null)
			{
				return;
			}

			Vector2 playerBase = targetCenters.Count > 0 ? targetCenters[0] : impactFloorPos + new Vector2(-170f, -80f);
			for (int i = 0; i < 6; i++)
			{
				Vector2 landOffset = new Vector2((i - 2.5f) * 120f + (EmbeddedAssetHelper.NextVisualInt(44) - 22f), EmbeddedAssetHelper.NextVisualInt(50) - 10f);
				Vector2 floorSpot = new Vector2(playerBase.X + 120f + landOffset.X, impactFloorPos.Y + landOffset.Y * 0.45f);
				float rockScale = 2.6f + EmbeddedAssetHelper.NextVisualInt(75) / 100f;
				float delay = i * 0.085f;

				Sprite2D? warnShadow = null;
				if (shadowTex != null)
				{
					warnShadow = CreatePixelSprite(parent, shadowTex, floorSpot, 47);
					warnShadow.Scale = new Vector2(0.25f, 0.20f);
					warnShadow.Modulate = new Color(0f, 0f, 0f, 0.0f);
					Tween wt = warnShadow.CreateTween();
					wt.TweenInterval(delay);
					wt.TweenProperty(warnShadow, "scale", new Vector2(rockScale * 0.34f, rockScale * 0.28f), 0.26f);
					wt.Parallel().TweenProperty(warnShadow, "modulate:a", 0.58f, 0.20f);
					wt.TweenInterval(0.24f);
					wt.TweenCallback(Callable.From(() =>
					{
						if (GodotObject.IsInstanceValid(warnShadow))
						{
							warnShadow.QueueFree();
						}
					}));
				}

				int variant = EmbeddedAssetHelper.NextVisualInt(7);
				Vector2 skyStart = floorSpot + new Vector2(0f, -680f);
				Sprite2D falling = CreatePixelSprite(parent, rockTex, skyStart, 130, new Rect2(variant * 32, 0, 32, 32));
				falling.Scale = Vector2.One * rockScale;
				falling.Visible = false;

				Tween ft = falling.CreateTween();
				ft.TweenInterval(delay + 0.22f);
				ft.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(falling))
					{
						falling.Visible = true;
					}
				}));
				ft.TweenProperty(falling, "global_position", floorSpot + new Vector2(0f, -24f), 0.25f).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
				ft.Parallel().TweenProperty(falling, "rotation", (i % 2 == 0 ? 1f : -1f) * MathF.PI * 1.4f, 0.25f);
				ft.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(falling))
					{
						falling.QueueFree();
					}
					SpawnRockPoof(floorSpot + new Vector2(0f, -22f), rockScale * 0.95f);
					SpawnDustPuff(floorSpot + new Vector2(0f, -12f), 1.8f, new Vector2(0f, -18f));
					SpawnRubbleChunks(floorSpot + new Vector2(0f, -18f), 4, 120f, -110f);
					PlayVariant(StoneImpactWavs, 0.50f, 1.0f, 1.18f, 45);
					Shake(ShakeStrength.Weak, ShakeDuration.Short);
				}));
			}

			await Task.Delay(560);
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlayWallImpactAndFallingRocksAsync failed: {ex.Message}");
		}
	}

	public static void PlayItemSpawnCelebrationVfx(Vector2 bossCenter)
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

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.78f, 1.0f, 60);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMON_POOF_1, 0.72f, 1.0f, 60);

			Texture2D? poofTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_POOF01);
			if (poofTex != null)
			{
				Sprite2D poof = CreatePixelSprite(parent, poofTex, bossCenter, 134, Poof01Frames[0]);
				poof.Scale = new Vector2(3.6f, 3.6f);
				PlayFrameSequence(poof, Poof01Frames, 0.045, fadeTail: true);
			}

			Texture2D? goldTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_GOLD_PARTICLE);
			Texture2D? coinTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_COIN_TEAR);
			for (int i = 0; i < 12; i++)
			{
				float ang = (MathF.PI * 2f / 12f) * i;
				Vector2 dir = new Vector2(MathF.Cos(ang), MathF.Sin(ang));
				Texture2D? t = (i % 2 == 0 && coinTex != null) ? coinTex : goldTex;
				if (t == null)
				{
					continue;
				}
				Sprite2D p = CreatePixelSprite(parent, t, bossCenter, 136, t == coinTex ? CoinFrames[i % CoinFrames.Length] : null);
				p.Scale = Vector2.One * (t == coinTex ? 1.85f : 2.2f);
				Tween tw = p.CreateTween().SetParallel();
				tw.TweenProperty(p, "global_position", bossCenter + dir * (135f + EmbeddedAssetHelper.NextVisualInt(85)), 0.58f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
				tw.TweenProperty(p, "modulate:a", 0f, 0.58f);
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(p))
					{
						p.QueueFree();
					}
				}));
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlayItemSpawnCelebrationVfx failed: {ex.Message}");
		}
	}

	public static void PlayDeathExplosionVfx(Vector2 bossCenter, Vector2 playerCenter, int refundedGold)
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

			Shake(ShakeStrength.Strong, ShakeDuration.Normal);
			PlayVariant(ExplosionWavs, 0.72f, 0.90f, 1.05f, 40);

			Texture2D? bloodTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_BLOOD_EXPLOSION);
			if (bloodTex != null)
			{
				Sprite2D burst = CreatePixelSprite(parent, bloodTex, bossCenter, 136, BloodExplosionFrames[0]);
				burst.Scale = new Vector2(4.2f, 4.2f);
				PlayFrameSequence(burst, BloodExplosionFrames, 0.055, fadeTail: true);
			}

			SpawnRubbleChunks(bossCenter, 12, 220f, -200f);
			for (int i = 0; i < 6; i++)
			{
				float ang = (MathF.PI * 2f / 6f) * i;
				SpawnDustPuff(bossCenter + new Vector2(MathF.Cos(ang) * 45f, MathF.Sin(ang) * 35f), 2.5f, new Vector2(MathF.Cos(ang) * 140f, MathF.Sin(ang) * 90f));
			}

			if (refundedGold > 0)
			{
				Texture2D? coinTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_COIN_TEAR);
				if (coinTex != null)
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.72f, 1.0f, 60);
					int shower = Math.Min(refundedGold, 10);
					for (int i = 0; i < shower; i++)
					{
						Sprite2D coin = CreatePixelSprite(parent, coinTex, bossCenter, 138, CoinFrames[i % CoinFrames.Length]);
						coin.Scale = new Vector2(1.9f, 1.9f);
						Vector2 mid = (bossCenter + playerCenter) * 0.5f + new Vector2(EmbeddedAssetHelper.NextVisualInt(80) - 40f, -180f - EmbeddedAssetHelper.NextVisualInt(70));
						float delay = i * 0.04f;
						Tween tw = coin.CreateTween();
						tw.TweenInterval(delay);
						tw.TweenMethod(Callable.From<float>(u =>
						{
							if (!GodotObject.IsInstanceValid(coin))
							{
								return;
							}
							float inv = 1f - u;
							coin.GlobalPosition = inv * inv * bossCenter + 2f * inv * u * mid + u * u * playerCenter;
							coin.RegionRect = CoinFrames[(i + (int)(u * 12f)) % CoinFrames.Length];
						}), 0f, 1f, 0.48f);
						tw.TweenCallback(Callable.From(() =>
						{
							if (GodotObject.IsInstanceValid(coin))
							{
								coin.QueueFree();
							}
						}));
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire][BumbinoVfx] PlayDeathExplosionVfx failed: {ex.Message}");
		}
	}
}
