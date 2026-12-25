using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// 遗物原版表现播放辅助类（严格仅播放从本地《以撒的结合：忏悔》提取的真实音效与 ANM2 对应视觉资源）。
/// 提供同帧/短窗口去重、全异常隔离、测试模式跳过与 Godot 节点安全生命周期管理。
/// </summary>
internal static class RelicPresentationHelper
{
	private static readonly Dictionary<string, long> LastPlayedTicks = new Dictionary<string, long>(StringComparer.Ordinal);
	private static long _pendingTeleportInUntilTick;

	public static readonly string[] ExplosionWavs = new string[]
	{
		AudioClipIds.RELIC_EXPLOSION_1,
		AudioClipIds.RELIC_EXPLOSION_2,
		AudioClipIds.RELIC_EXPLOSION_3
	};

	public static readonly string[] SummonPoofWavs = new string[]
	{
		AudioClipIds.RELIC_SUMMON_POOF_1,
		AudioClipIds.RELIC_SUMMON_POOF_2
	};

	public static readonly string[] RockCrumbleKeys = new string[]
	{
		AudioClipIds.ROCK_CRUMBLE_0,
		AudioClipIds.ROCK_CRUMBLE_2,
		AudioClipIds.ROCK_CRUMBLE_3
	};

	public static readonly string[] MomStompWavs = new string[]
	{
		AudioClipIds.SFX_MOM_STOMP,
		AudioClipIds.SFX_MOM_STOMP_2,
		AudioClipIds.SFX_MOM_STOMP_3
	};

	public static readonly string[] MomGroundPoundWavs = new string[]
	{
		AudioClipIds.SFX_MOM_GROUND_POUND_1,
		AudioClipIds.SFX_MOM_GROUND_POUND_2
	};

	public static readonly string[] MomVoxWavs = new string[]
	{
		AudioClipIds.SFX_MOM_VOX_1,
		AudioClipIds.SFX_MOM_VOX_2,
		AudioClipIds.SFX_MOM_VOX_3
	};

	// 1000.001_Bomb Explosion.anm2 (30 FPS, Layer 0: 12 frames 96x96)
	private static readonly (Rect2 Region, float DelaySec, float Alpha)[] ExplosionFrames = new (Rect2, float, float)[]
	{
		(new Rect2(0, 0, 96, 96), 1f / 30f, 1.0f),
		(new Rect2(96, 0, 96, 96), 1f / 30f, 1.0f),
		(new Rect2(192, 0, 96, 96), 1f / 30f, 1.0f),
		(new Rect2(288, 0, 96, 96), 1f / 30f, 1.0f),
		(new Rect2(0, 96, 96, 96), 1f / 30f, 1.0f),
		(new Rect2(96, 96, 96, 96), 2f / 30f, 1.0f),
		(new Rect2(192, 96, 96, 96), 2f / 30f, 200f / 255f),
		(new Rect2(288, 96, 96, 96), 2f / 30f, 125f / 255f),
		(new Rect2(0, 192, 96, 96), 2f / 30f, 75f / 255f),
		(new Rect2(96, 192, 96, 96), 2f / 30f, 50f / 255f),
		(new Rect2(192, 192, 96, 96), 2f / 30f, 25f / 255f),
		(new Rect2(288, 192, 96, 96), 2f / 30f, 0.0f)
	};

	// 1000.034_Fart.anm2 (30 FPS, Layer 0: 13 frames 96x96, delay=2 each)
	private static readonly Rect2[] FartFrames = new Rect2[]
	{
		new Rect2(0, 0, 96, 96),
		new Rect2(96, 0, 96, 96),
		new Rect2(192, 0, 96, 96),
		new Rect2(288, 0, 96, 96),
		new Rect2(0, 96, 96, 96),
		new Rect2(96, 96, 96, 96),
		new Rect2(192, 96, 96, 96),
		new Rect2(288, 96, 96, 96),
		new Rect2(0, 192, 96, 96),
		new Rect2(96, 192, 96, 96),
		new Rect2(192, 192, 96, 96),
		new Rect2(288, 192, 96, 96),
		new Rect2(0, 288, 96, 96)
	};

	// 1000.031_Dr. Fetus Rocket.anm2 (Falling: 2 frames 32x64)
	private static readonly Rect2[] MissileFrames = new Rect2[]
	{
		new Rect2(0, 0, 32, 64),
		new Rect2(32, 0, 32, 64)
	};

	private static bool CanPlayVisualOrAudio()
	{
		return !TestMode.IsOn && !NonInteractiveMode.IsActive;
	}

	private static bool TryAcquireDebounce(string key, int dedupMs)
	{
		if (dedupMs <= 0)
		{
			return true;
		}
		long now = System.Environment.TickCount64;
		if (LastPlayedTicks.TryGetValue(key, out long last) && now - last < dedupMs)
		{
			return false;
		}
		LastPlayedTicks[key] = now;
		return true;
	}

	private const int FartPoopGlobalCooldownMs = 8000;

	private static bool IsFartOrPoopSfx(string key)
	{
		if (string.IsNullOrEmpty(key)) return false;
		return key.Contains("fart", StringComparison.OrdinalIgnoreCase)
			|| key.Contains("poop", StringComparison.OrdinalIgnoreCase)
			|| key.Contains("vomit", StringComparison.OrdinalIgnoreCase);
	}

	private static readonly string[] ShortFartPckKeys = new string[]
	{
		AudioClipIds.FART_1,
		AudioClipIds.FART_2,
		AudioClipIds.FART_3,
		AudioClipIds.FART_4,
		AudioClipIds.FART_5
	};

	public static void PlayEmbeddedSfx(string fileName, float volume = 0.72f, float pitch = 1.0f, int dedupMs = 60)
	{
		if (!CanPlayVisualOrAudio() || string.IsNullOrEmpty(fileName))
		{
			return;
		}
		try
		{
			if (IsFartOrPoopSfx(fileName))
			{
				if (!TryAcquireDebounce("global:fart_poop_sfx", Math.Max(dedupMs, FartPoopGlobalCooldownMs)))
				{
					return;
				}
				volume = Math.Min(volume, 0.40f);
			}
			else if (!TryAcquireDebounce("emb:" + fileName, dedupMs))
			{
				return;
			}
			EmbeddedAssetHelper.PlayEmbeddedWav(fileName, linearVolume: volume, pitchScale: pitch);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayEmbeddedSfx({fileName}) failed: {ex.Message}");
		}
	}

	public static void PlayEmbeddedSfxVariant(string[] fileNames, float volume = 0.72f, float pitch = 1.0f, int dedupMs = 60)
	{
		if (!CanPlayVisualOrAudio() || fileNames == null || fileNames.Length == 0)
		{
			return;
		}
		try
		{
			if (IsFartOrPoopSfx(fileNames[0]))
			{
				if (!TryAcquireDebounce("global:fart_poop_sfx", Math.Max(dedupMs, FartPoopGlobalCooldownMs)))
				{
					return;
				}
				volume = Math.Min(volume, 0.40f);
			}
			else
			{
				string groupKey = "embgrp:" + fileNames[0];
				if (!TryAcquireDebounce(groupKey, dedupMs))
				{
					return;
				}
			}
			string picked = fileNames[EmbeddedAssetHelper.NextVisualInt(fileNames.Length)];
			EmbeddedAssetHelper.PlayEmbeddedWav(picked, linearVolume: volume, pitchScale: pitch);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayEmbeddedSfxVariant failed: {ex.Message}");
		}
	}

	public static void PlayPckSfx(string soundKey, float volume = 0.65f, float pitch = 1.0f, int dedupMs = 60)
	{
		if (!CanPlayVisualOrAudio() || string.IsNullOrEmpty(soundKey))
		{
			return;
		}
		try
		{
			if (IsFartOrPoopSfx(soundKey))
			{
				if (!TryAcquireDebounce("global:fart_poop_sfx", Math.Max(dedupMs, FartPoopGlobalCooldownMs)))
				{
					return;
				}
				volume = Math.Min(volume, 0.40f);
			}
			else if (!TryAcquireDebounce("pck:" + soundKey, dedupMs))
			{
				return;
			}
			AudioPlaybackService.Instance?.PlaySound(soundKey, volume, pitch);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayPckSfx({soundKey}) failed: {ex.Message}");
		}
	}

	public static void PlayPckSfxVariant(string[] soundKeys, float volume = 0.65f, float pitch = 1.0f, int dedupMs = 60)
	{
		if (!CanPlayVisualOrAudio() || soundKeys == null || soundKeys.Length == 0)
		{
			return;
		}
		try
		{
			if (IsFartOrPoopSfx(soundKeys[0]))
			{
				if (!TryAcquireDebounce("global:fart_poop_sfx", Math.Max(dedupMs, FartPoopGlobalCooldownMs)))
				{
					return;
				}
				volume = Math.Min(volume, 0.40f);
			}
			else
			{
				string groupKey = "pckgrp:" + soundKeys[0];
				if (!TryAcquireDebounce(groupKey, dedupMs))
				{
					return;
				}
			}
			string picked = soundKeys[EmbeddedAssetHelper.NextVisualInt(soundKeys.Length)];
			AudioPlaybackService.Instance?.PlaySound(picked, volume, pitch);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayPckSfxVariant failed: {ex.Message}");
		}
	}

	public static void PlayShortFartSfx(float volume = 0.38f, float pitch = 1.0f)
	{
		PlayPckSfxVariant(ShortFartPckKeys, volume, pitch, FartPoopGlobalCooldownMs);
	}

	/// <summary>
	/// 播放原版 Giantbook 全屏书页特效（对应 gfx/ui/giantbook/giantbook.anm2 的 Appear / Shake 时序）。
	/// 挂载于顶层 CanvasLayer，支持战斗内外场景，不阻挡输入且自动清理。
	/// </summary>
	public static void PlayGiantBookOverlay(string pngFileName, bool shake = false)
	{
		if (!CanPlayVisualOrAudio() || string.IsNullOrEmpty(pngFileName))
		{
			return;
		}
		try
		{
			if (!TryAcquireDebounce("gb:" + pngFileName, 120))
			{
				return;
			}
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(pngFileName);
			Node? host = (Node?)NRun.Instance?.GlobalUi ?? NGame.Instance;
			if (tex == null || host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}

			CanvasLayer layer = new CanvasLayer
			{
				Name = "IsaacGiantBookOverlay",
				Layer = 120
			};
			host.AddChild(layer);

			Vector2 viewportSize = layer.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
			Vector2 center = viewportSize * 0.5f;

			Sprite2D sprite = new Sprite2D
			{
				Texture = tex,
				Centered = true,
				Position = center,
				Scale = Vector2.One * 1.1f,
				Modulate = new Color(1f, 1f, 1f, 0f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			layer.AddChild(sprite);

			Tween tween = layer.CreateTween();
			tween.SetParallel(true);
			tween.TweenProperty(sprite, "scale", Vector2.One * 2.2f, 0.20)
				.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
			tween.TweenProperty(sprite, "modulate:a", 0.96f, 0.16);

			tween.Chain().SetParallel(false);
			if (shake)
			{
				for (int i = 0; i < 9; i++)
				{
					float dx = (i % 2 == 0) ? 10f : -10f;
					float dy = (i % 3 == 0) ? 6f : -6f;
					tween.TweenProperty(sprite, "position", center + new Vector2(dx, dy), 0.045);
				}
				tween.TweenProperty(sprite, "position", center, 0.045);
			}
			else
			{
				tween.TweenProperty(sprite, "scale", Vector2.One * 2.32f, 0.42);
			}

			tween.Chain().SetParallel(true);
			tween.TweenProperty(sprite, "scale", Vector2.One * 3.4f, 0.24)
				.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Quad);
			tween.TweenProperty(sprite, "modulate:a", 0f, 0.24);

			tween.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(layer))
				{
					layer.QueueFree();
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayGiantBookOverlay({pngFileName}) failed: {ex.Message}");
		}
	}

	/// <summary>
	/// 在指定生物位置播放原版爆炸帧动画（1000.001_Bomb Explosion.anm2，30 FPS）。
	/// </summary>
	public static void PlayExplosionVfx(Creature? target, float scale = 2.6f)
	{
		if (!CanPlayVisualOrAudio() || target == null)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			NCreature? targetNode = room?.GetCreatureNode(target);
			if (room == null || container == null || !GodotObject.IsInstanceValid(container) || targetNode == null || !GodotObject.IsInstanceValid(targetNode))
			{
				return;
			}
			PlayExplosionAtPosition(container, targetNode.VfxSpawnPosition, scale);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayExplosionVfx failed: {ex.Message}");
		}
	}

	private static void PlayExplosionAtPosition(Control container, Vector2 position, float scale)
	{
		Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_EXPLOSION);
		if (tex == null || !GodotObject.IsInstanceValid(container))
		{
			return;
		}

		Sprite2D sprite = new Sprite2D
		{
			Name = "IsaacExplosionVfx",
			Texture = tex,
			RegionEnabled = true,
			RegionRect = ExplosionFrames[0].Region,
			Centered = true,
			Position = position,
			Scale = Vector2.One * scale,
			ZIndex = 125,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		container.AddChild(sprite);

		Tween tween = sprite.CreateTween();
		for (int i = 0; i < ExplosionFrames.Length; i++)
		{
			var frame = ExplosionFrames[i];
			tween.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.RegionRect = frame.Region;
					sprite.Modulate = new Color(1f, 1f, 1f, frame.Alpha);
				}
			}));
			tween.TweenInterval(frame.DelaySec);
		}
		tween.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(sprite))
			{
				sprite.QueueFree();
			}
		};
	}

	/// <summary>
	/// 在指定生物位置播放原版毒气/屁云帧动画（1000.034_Fart.anm2，30 FPS，13 帧）。
	/// </summary>
	public static void PlayFartCloudVfx(Creature? target, Color? tint = null, float scale = 2.4f)
	{
		if (!CanPlayVisualOrAudio() || target == null)
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			NCreature? targetNode = room?.GetCreatureNode(target);
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_FART);
			if (room == null || container == null || !GodotObject.IsInstanceValid(container) ||
				targetNode == null || !GodotObject.IsInstanceValid(targetNode) || tex == null)
			{
				return;
			}

			Color finalTint = tint ?? Colors.White;
			Sprite2D sprite = new Sprite2D
			{
				Name = "IsaacFartVfx",
				Texture = tex,
				RegionEnabled = true,
				RegionRect = FartFrames[0],
				Centered = true,
				Position = targetNode.VfxSpawnPosition,
				Scale = Vector2.One * scale,
				Modulate = finalTint,
				ZIndex = 120,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			container.AddChild(sprite);

			const double frameDelay = 2.0 / 30.0;
			Tween tween = sprite.CreateTween();
			for (int i = 0; i < FartFrames.Length; i++)
			{
				Rect2 rect = FartFrames[i];
				float alpha = (i >= FartFrames.Length - 3)
					? finalTint.A * (1f - (i - (FartFrames.Length - 4)) / 4f)
					: finalTint.A;
				tween.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(sprite))
					{
						sprite.RegionRect = rect;
						sprite.Modulate = new Color(finalTint.R, finalTint.G, finalTint.B, alpha);
					}
				}));
				tween.TweenInterval(frameDelay);
			}
			tween.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.QueueFree();
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayFartCloudVfx failed: {ex.Message}");
		}
	}

	/// <summary>
	/// 播放博士的遥控器原版空袭序列：准星锁定（1000.030）+ 警告音效 -> 导弹坠落（1000.031）-> 爆炸（1000.001 + explosion_strong）。
	/// 若非战斗界面或测试模式，立即返回不阻塞机制。
	/// </summary>
	public static async Task PlayDoctorsRemoteStrikeAsync(Creature? target)
	{
		if (!CanPlayVisualOrAudio() || target == null)
		{
			return;
		}
		Sprite2D? targetSprite = null;
		Sprite2D? missileSprite = null;
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			NCreature? targetNode = room?.GetCreatureNode(target);
			if (room == null || container == null || !GodotObject.IsInstanceValid(container) ||
				targetNode == null || !GodotObject.IsInstanceValid(targetNode))
			{
				PlayEmbeddedSfxVariant(ExplosionWavs, volume: 0.72f);
				return;
			}

			Vector2 hitPos = targetNode.VfxSpawnPosition;
			Vector2 footPos = targetNode.GetBottomOfHitbox();
			Texture2D? targetTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_TARGET);
			Texture2D? missileTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_MISSILE);

			PlayEmbeddedSfx(AudioClipIds.RELIC_DRSREMOTE_WARNING, volume: 0.72f);

			if (targetTex != null)
			{
				targetSprite = new Sprite2D
				{
					Name = "IsaacDoctorsRemoteTarget",
					Texture = targetTex,
					Centered = true,
					Position = footPos,
					Scale = Vector2.One * 3.0f,
					ZIndex = 122,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				container.AddChild(targetSprite);
			}

			for (int blink = 0; blink < 4; blink++)
			{
				if (targetSprite != null && GodotObject.IsInstanceValid(targetSprite))
				{
					targetSprite.Modulate = (blink % 2 == 0) ? Colors.White : new Color(1f, 0.35f, 0.35f, 0.65f);
				}
				await Cmd.Wait(0.055f, ignoreCombatEnd: true);
			}

			if (missileTex != null && GodotObject.IsInstanceValid(container))
			{
				Vector2 startPos = hitPos + new Vector2(0f, -650f);
				missileSprite = new Sprite2D
				{
					Name = "IsaacDoctorsRemoteMissile",
					Texture = missileTex,
					RegionEnabled = true,
					RegionRect = MissileFrames[0],
					Centered = true,
					Position = startPos,
					Scale = Vector2.One * 2.6f,
					ZIndex = 124,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				container.AddChild(missileSprite);

				const int steps = 7;
				for (int s = 1; s <= steps; s++)
				{
					if (missileSprite != null && GodotObject.IsInstanceValid(missileSprite))
					{
						float t = s / (float)steps;
						missileSprite.Position = startPos.Lerp(hitPos, t * t);
						missileSprite.RegionRect = MissileFrames[s % MissileFrames.Length];
					}
					await Cmd.Wait(0.03f, ignoreCombatEnd: true);
				}
			}

			if (targetSprite != null && GodotObject.IsInstanceValid(targetSprite))
			{
				targetSprite.QueueFree();
				targetSprite = null;
			}
			if (missileSprite != null && GodotObject.IsInstanceValid(missileSprite))
			{
				missileSprite.QueueFree();
				missileSprite = null;
			}

			PlayEmbeddedSfxVariant(ExplosionWavs, volume: 0.78f);
			if (GodotObject.IsInstanceValid(container))
			{
				PlayExplosionAtPosition(container, hitPos, 2.8f);
			}
			NGame.Instance?.ScreenShake(ShakeStrength.Medium, ShakeDuration.Short);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayDoctorsRemoteStrikeAsync failed: {ex.Message}");
		}
		finally
		{
			if (targetSprite != null && GodotObject.IsInstanceValid(targetSprite))
			{
				targetSprite.QueueFree();
			}
			if (missileSprite != null && GodotObject.IsInstanceValid(missileSprite))
			{
				missileSprite.QueueFree();
			}
		}
	}

	// =========================================================================
	// 传送公共表现（愚者卡 The Fool 与 Teleport! 共用）
	// 复用原版 001.000_player.anm2 TeleportUp/Down 曲线 + 007.005_lightbeam + 1000.050_lightbeamimpact
	// =========================================================================

	public static void MarkPendingTeleportIn(int validWindowMs = 6000)
	{
		if (!CanPlayVisualOrAudio())
		{
			return;
		}
		_pendingTeleportInUntilTick = System.Environment.TickCount64 + Math.Max(1000, validWindowMs);
	}

	public static async Task PlayTeleportOutAsync(Creature? actor, bool playSfx = true, bool restoreVisualsAtEnd = false)
	{
		if (!CanPlayVisualOrAudio())
		{
			return;
		}
		if (playSfx)
		{
			PlayEmbeddedSfx(AudioClipIds.RELIC_TELEPORT, 0.75f, 1.0f, dedupMs: 120);
		}

		CanvasLayer? fallbackLayer = null;
		Node2D? beamRoot = null;
		ColorRect? warpFlash = null;
		NCreatureVisuals? visuals = null;
		Vector2 origScale = Vector2.One;
		Vector2 origPos = Vector2.Zero;
		Color origModulate = Colors.White;
		bool modifiedVisuals = false;

		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? vfxContainer = room?.CombatVfxContainer;
			NCreature? actorNode = (room != null && actor != null) ? room.GetCreatureNode(actor) : null;
			Node? host = (Node?)vfxContainer ?? (Node?)NRun.Instance?.GlobalUi ?? NGame.Instance;
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}

			Vector2 footPos;
			bool inCombatOnActor = actorNode != null && GodotObject.IsInstanceValid(actorNode)
				&& vfxContainer != null && GodotObject.IsInstanceValid(vfxContainer);
			if (inCombatOnActor && actorNode != null)
			{
				footPos = actorNode.GetBottomOfHitbox();
				visuals = actorNode.Visuals;
				if (visuals != null && GodotObject.IsInstanceValid(visuals))
				{
					origScale = visuals.Scale;
					origPos = visuals.Position;
					origModulate = visuals.Modulate;
				}
			}
			else
			{
				fallbackLayer = new CanvasLayer { Name = "IsaacTeleportOverlayLayer", Layer = 118 };
				host.AddChild(fallbackLayer);
				host = fallbackLayer;
				Vector2 vp = fallbackLayer.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
				if (vp.X < 320f || vp.Y < 200f)
				{
					vp = new Vector2(1920f, 1080f);
				}
				footPos = new Vector2(vp.X * 0.5f, vp.Y * 0.62f);

				warpFlash = new ColorRect
				{
					AnchorLeft = 0f,
					AnchorTop = 0f,
					AnchorRight = 1f,
					AnchorBottom = 1f,
					Color = new Color(1f, 0.98f, 0.88f, 0f),
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				fallbackLayer.AddChild(warpFlash);
				Tween fTw = fallbackLayer.CreateTween();
				fTw.TweenProperty(warpFlash, "color:a", 0.30f, 0.12).SetEase(Tween.EaseType.Out);
				fTw.TweenProperty(warpFlash, "color:a", 0f, 0.20).SetEase(Tween.EaseType.In);
			}

			beamRoot = SpawnTeleportStreakNodes(host, footPos);

			if (visuals != null && GodotObject.IsInstanceValid(visuals))
			{
				modifiedVisuals = true;
				// 001.000_player.anm2 TeleportUp curve: anticipation squash -> bright vertical streak launch
				Tween charTw = visuals.CreateTween();
				charTw.TweenProperty(visuals, "scale", new Vector2(origScale.X * 1.35f, origScale.Y * 0.65f), 0.05)
					.SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
				charTw.TweenProperty(visuals, "scale", new Vector2(origScale.X * 1.75f, origScale.Y * 0.52f), 0.04)
					.SetEase(Tween.EaseType.Out);
				charTw.Chain().SetParallel(true);
				charTw.TweenProperty(visuals, "scale", new Vector2(origScale.X * 0.12f, origScale.Y * 4.8f), 0.15)
					.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
				charTw.TweenProperty(visuals, "position:y", origPos.Y - 400f, 0.15)
					.SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
				charTw.TweenProperty(visuals, "modulate", new Color(2.4f, 2.4f, 2.4f, 0f), 0.14).SetDelay(0.02);
			}

			if (beamRoot != null && GodotObject.IsInstanceValid(beamRoot))
			{
				beamRoot.Scale = new Vector2(0.18f, 1.0f);
				beamRoot.Modulate = new Color(1f, 1f, 1f, 0f);
				Tween beamTw = beamRoot.CreateTween();
				beamTw.SetParallel(true);
				beamTw.TweenProperty(beamRoot, "scale:x", 1.25f, 0.10).SetDelay(0.05).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
				beamTw.TweenProperty(beamRoot, "modulate:a", 0.92f, 0.08).SetDelay(0.05);
				beamTw.Chain().SetParallel(true);
				beamTw.TweenProperty(beamRoot, "scale:x", 0.04f, 0.16).SetEase(Tween.EaseType.In);
				beamTw.TweenProperty(beamRoot, "modulate:a", 0f, 0.16);
			}

			await Cmd.Wait(0.32f, ignoreCombatEnd: true);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTeleportOutAsync failed: {ex.Message}");
		}
		finally
		{
			if (beamRoot != null && GodotObject.IsInstanceValid(beamRoot))
			{
				beamRoot.QueueFree();
			}
			if (fallbackLayer != null && GodotObject.IsInstanceValid(fallbackLayer))
			{
				fallbackLayer.QueueFree();
			}
			if (modifiedVisuals && visuals != null && GodotObject.IsInstanceValid(visuals))
			{
				if (restoreVisualsAtEnd)
				{
					visuals.Scale = origScale;
					visuals.Position = origPos;
					visuals.Modulate = origModulate;
				}
				else
				{
					NCreatureVisuals capturedVisuals = visuals;
					Vector2 capturedScale = origScale;
					Vector2 capturedPos = origPos;
					Color capturedMod = origModulate;
					TaskHelper.RunSafely(RestoreVisualsSafetyAsync(capturedVisuals, capturedScale, capturedPos, capturedMod));
				}
			}
		}
	}

	private static async Task RestoreVisualsSafetyAsync(NCreatureVisuals visuals, Vector2 origScale, Vector2 origPos, Color origModulate)
	{
		try
		{
			await Task.Delay(1400);
			if (GodotObject.IsInstanceValid(visuals))
			{
				visuals.Scale = origScale;
				visuals.Position = origPos;
				visuals.Modulate = origModulate;
			}
		}
		catch
		{
		}
	}

	public static void TryPlayPendingTeleportIn()
	{
		if (!CanPlayVisualOrAudio() || _pendingTeleportInUntilTick <= 0)
		{
			return;
		}
		if (System.Environment.TickCount64 > _pendingTeleportInUntilTick)
		{
			_pendingTeleportInUntilTick = 0;
			return;
		}
		_pendingTeleportInUntilTick = 0;
		TaskHelper.RunSafely(PlayTeleportInDeferredAsync());
	}

	private static async Task PlayTeleportInDeferredAsync()
	{
		try
		{
			await Task.Delay(90);
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			if (room == null || container == null || !GodotObject.IsInstanceValid(container))
			{
				return;
			}

			RunState? runState = RunManager.Instance?.DebugOnlyGetState();
			Player? localPlayer = runState?.Players.Count > 0 ? runState.Players[0] : null;
			Creature? playerCreature = localPlayer?.Creature;
			NCreature? actorNode = playerCreature != null ? room.GetCreatureNode(playerCreature) : null;
			NCreatureVisuals? visuals = actorNode?.Visuals;

			Vector2 footPos = (actorNode != null && GodotObject.IsInstanceValid(actorNode))
				? actorNode.GetBottomOfHitbox()
				: new Vector2(560f, 680f);

			Node2D? beamRoot = SpawnTeleportStreakNodes(container, footPos);
			if (beamRoot != null && GodotObject.IsInstanceValid(beamRoot))
			{
				beamRoot.Scale = new Vector2(1.25f, 1.0f);
				Tween beamTw = beamRoot.CreateTween();
				beamTw.TweenInterval(0.10);
				beamTw.Chain().SetParallel(true);
				beamTw.TweenProperty(beamRoot, "scale:x", 0.04f, 0.18).SetEase(Tween.EaseType.In);
				beamTw.TweenProperty(beamRoot, "modulate:a", 0f, 0.18);
				beamTw.Finished += () =>
				{
					if (GodotObject.IsInstanceValid(beamRoot))
					{
						beamRoot.QueueFree();
					}
				};
			}

			if (visuals != null && GodotObject.IsInstanceValid(visuals))
			{
				Vector2 origScale = visuals.Scale;
				Vector2 origPos = visuals.Position;
				Color origMod = visuals.Modulate;

				visuals.Scale = new Vector2(origScale.X * 0.12f, origScale.Y * 4.6f);
				visuals.Position = new Vector2(origPos.X, origPos.Y - 380f);
				visuals.Modulate = new Color(2.0f, 2.0f, 2.0f, 0f);

				Tween tw = visuals.CreateTween();
				tw.SetParallel(true);
				tw.TweenProperty(visuals, "position:y", origPos.Y, 0.16).SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
				tw.TweenProperty(visuals, "scale", new Vector2(origScale.X * 1.65f, origScale.Y * 0.58f), 0.16).SetEase(Tween.EaseType.In);
				tw.TweenProperty(visuals, "modulate", origMod, 0.12);
				tw.Chain().SetParallel(false);
				tw.TweenProperty(visuals, "scale", new Vector2(origScale.X * 0.92f, origScale.Y * 1.08f), 0.07).SetEase(Tween.EaseType.Out);
				tw.TweenProperty(visuals, "scale", origScale, 0.08).SetEase(Tween.EaseType.Out);
				tw.Finished += () =>
				{
					if (GodotObject.IsInstanceValid(visuals))
					{
						visuals.Scale = origScale;
						visuals.Position = origPos;
						visuals.Modulate = origMod;
					}
				};
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTeleportInDeferredAsync failed: {ex.Message}");
		}
	}

	private static Node2D? SpawnTeleportStreakNodes(Node host, Vector2 footPos)
	{
		if (!GodotObject.IsInstanceValid(host))
		{
			return null;
		}
		Texture2D? beamTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_LIGHTBEAM);
		Texture2D? impactTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_LIGHTBEAM_IMPACT);

		Node2D root = new Node2D
		{
			Name = "IsaacTeleportBeam",
			Position = footPos,
			ZIndex = 138
		};
		host.AddChild(root);

		CanvasItemMaterial addMat = new CanvasItemMaterial
		{
			BlendMode = CanvasItemMaterial.BlendModeEnum.Add
		};

		if (beamTex != null)
		{
			// Single seamless stretched light column (007.005_lightbeam.anm2 column rect: 416,0,32,64)
			Sprite2D streak = new Sprite2D
			{
				Texture = beamTex,
				RegionEnabled = true,
				RegionRect = new Rect2(416, 0, 32, 64),
				Centered = true,
				Position = new Vector2(0f, -520f),
				Scale = new Vector2(2.6f, 18.0f),
				Material = addMat,
				Modulate = new Color(1.0f, 0.98f, 0.88f, 0.82f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			root.AddChild(streak);
		}

		if (impactTex != null)
		{
			Sprite2D ring = new Sprite2D
			{
				Texture = impactTex,
				RegionEnabled = true,
				RegionRect = new Rect2(0, 0, 64, 64),
				Centered = true,
				Position = Vector2.Zero,
				Scale = new Vector2(2.8f, 1.15f),
				Material = addMat,
				Modulate = new Color(1.0f, 0.98f, 0.90f, 0.90f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			root.AddChild(ring);
		}

		return root;
	}

	/// <summary>
	/// 太阳卡（XIX - The Sun）：播放原版 Giantbook_005_Tarot 放大书页 + 暖金色全屏闪光反馈。
	/// </summary>
	public static async Task PlayTheSunOverlayAsync()
	{
		if (!CanPlayVisualOrAudio())
		{
			return;
		}
		try
		{
			PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_THE_SUN, shake: false);
			Node? host = (Node?)NRun.Instance?.GlobalUi ?? NGame.Instance;
			if (host != null && GodotObject.IsInstanceValid(host))
			{
				CanvasLayer flashLayer = new CanvasLayer
				{
					Name = "IsaacSunFlashOverlay",
					Layer = 119
				};
				ColorRect flashRect = new ColorRect
				{
					AnchorLeft = 0f,
					AnchorTop = 0f,
					AnchorRight = 1f,
					AnchorBottom = 1f,
					Color = new Color(1.0f, 0.95f, 0.68f, 0f),
					MouseFilter = Control.MouseFilterEnum.Ignore
				};
				flashLayer.AddChild(flashRect);
				host.AddChild(flashLayer);

				Tween tw = flashLayer.CreateTween();
				tw.TweenProperty(flashRect, "color:a", 0.45f, 0.16).SetEase(Tween.EaseType.Out);
				tw.TweenProperty(flashRect, "color:a", 0f, 0.44).SetEase(Tween.EaseType.In);
				tw.Finished += () =>
				{
					if (GodotObject.IsInstanceValid(flashLayer))
					{
						flashLayer.QueueFree();
					}
				};
			}
			await Cmd.Wait(0.22f, ignoreCombatEnd: true);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayTheSunOverlayAsync failed: {ex.Message}");
		}
	}

	// =========================================================================
	// 妈妈的脚踩踏表现（女祭司正/逆位共用）
	// 复用原版 1000.029_mom foot stomp.anm2（boss_054_momleg.png 仅下半截小腿+高跟鞋 + shadow.png）
	// 与原版多层重踏音效（forest boss stomp 1-3 + hellboss ground pound 1-2 + rock crumble + mom vox 1-3）
	// =========================================================================

	public static async Task PlayMomsFootStompAsync(
		Creature? target,
		Func<Task> onImpactAsync,
		float footScale = 2.45f,
		float holdSeconds = 0.28f,
		float shadowLeadSeconds = 0.36f,
		bool playVox = true)
	{
		if (onImpactAsync == null)
		{
			return;
		}
		bool impactExecuted = false;
		Sprite2D? shadowSprite = null;
		Node2D? stompRoot = null;

		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			NCreature? targetNode = (room != null && target != null) ? room.GetCreatureNode(target) : null;
			Texture2D? momTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_MOM_FOOT);
			Texture2D? shadowTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_SHADOW);

			if (!CanPlayVisualOrAudio()
				|| room == null
				|| container == null
				|| !GodotObject.IsInstanceValid(container)
				|| targetNode == null
				|| !GodotObject.IsInstanceValid(targetNode)
				|| momTex == null)
			{
				impactExecuted = true;
				await onImpactAsync();
				return;
			}

			Vector2 footPos = targetNode.GetBottomOfHitbox();
			Vector2 dropStart = footPos + new Vector2(0f, -1120f);
			float leadSec = Math.Max(0.12f, shadowLeadSeconds);

			// Stage 1: Circular shadow telegraph + Mom vocal cue
			if (playVox)
			{
				PlayEmbeddedSfxVariant(MomVoxWavs, volume: 0.78f, pitch: 1.0f, dedupMs: 80);
			}

			if (shadowTex != null)
			{
				Vector2 shadowStartScale = new Vector2(0.85f, 1.05f) * (footScale * 0.58f);
				Vector2 shadowTargetScale = new Vector2(1.55f, 1.85f) * (footScale * 0.58f);
				shadowSprite = new Sprite2D
				{
					Name = "IsaacMomShadow",
					Texture = shadowTex,
					Centered = true,
					Position = footPos + new Vector2(0f, 8f),
					Scale = shadowStartScale,
					Modulate = new Color(0f, 0f, 0f, 0.45f),
					ZIndex = 128,
					TextureFilter = CanvasItem.TextureFilterEnum.Nearest
				};
				container.AddChild(shadowSprite);

				Tween shadowTw = shadowSprite.CreateTween();
				shadowTw.TweenProperty(shadowSprite, "scale", shadowTargetScale * 1.08f, leadSec * 0.72f)
					.SetEase(Tween.EaseType.Out);
				shadowTw.Parallel().TweenProperty(shadowSprite, "modulate:a", 0.88f, leadSec * 0.72f);

				shadowTw.TweenProperty(shadowSprite, "scale", shadowTargetScale, leadSec * 0.28f)
					.SetEase(Tween.EaseType.In);
				shadowTw.Parallel().TweenProperty(shadowSprite, "modulate:a", 0.94f, leadSec * 0.28f);
			}

			await Cmd.Wait(leadSec, ignoreCombatEnd: true);

			if (!GodotObject.IsInstanceValid(container))
			{
				impactExecuted = true;
				await onImpactAsync();
				return;
			}

			// Stage 2: High-velocity drop (lower leg + high-heel shoe ONLY, no TopLeg)
			stompRoot = new Node2D
			{
				Name = "IsaacMomFootStomp",
				Position = dropStart,
				Scale = new Vector2(footScale * 0.82f, footScale * 1.22f),
				ZIndex = 134
			};
			container.AddChild(stompRoot);

			Sprite2D footSprite = new Sprite2D
			{
				Texture = momTex,
				RegionEnabled = true,
				RegionRect = new Rect2(0, 0, 160, 192),
				Centered = true,
				Position = new Vector2(0f, -84f),
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			stompRoot.AddChild(footSprite);

			const int dropSteps = 4;
			for (int s = 1; s <= dropSteps; s++)
			{
				float t = s / (float)dropSteps;
				if (GodotObject.IsInstanceValid(stompRoot))
				{
					stompRoot.Position = dropStart.Lerp(footPos, t * t * t);
				}
				await Cmd.Wait(0.018f, ignoreCombatEnd: true);
			}

			// Stage 3: Heavy impact, layered original SFX, shockwave & damage
			if (GodotObject.IsInstanceValid(stompRoot))
			{
				stompRoot.Position = footPos;
				stompRoot.Scale = new Vector2(footScale * 1.28f, footScale * 0.72f);
			}

			PlayEmbeddedSfxVariant(MomStompWavs, volume: 1.0f, pitch: 0.96f, dedupMs: 30);
			PlayEmbeddedSfxVariant(MomGroundPoundWavs, volume: 0.88f, pitch: 0.94f, dedupMs: 30);
			PlayPckSfxVariant(RockCrumbleKeys, volume: 0.72f, pitch: 0.98f, dedupMs: 30);

			try
			{
				NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Normal);
				if (target != null && room != null)
				{
					room.PlaySplashVfx(target, Colors.DarkRed);
				}
				PlayPoofSmallAtPosition(footPos + new Vector2(-68f, -12f), new Color(0.82f, 0.78f, 0.72f, 0.9f), scale: 1.8f);
				PlayPoofSmallAtPosition(footPos + new Vector2(68f, -12f), new Color(0.82f, 0.78f, 0.72f, 0.9f), scale: 1.8f);
				SpawnStompShockwaveRing(container, footPos);
			}
			catch
			{
			}

			impactExecuted = true;
			await onImpactAsync();

			// Stage 4: Post-stomp leg vibration with elastic scale recovery
			Vector2[] vibOffsets = new Vector2[]
			{
				new Vector2(14f, -4f),
				new Vector2(-13f, 3f),
				new Vector2(11f, -3f),
				new Vector2(-9f, 2f),
				new Vector2(7f, -2f),
				new Vector2(-5f, 1f),
				new Vector2(3f, -1f),
				Vector2.Zero
			};
			Vector2 squashScale = new Vector2(footScale * 1.28f, footScale * 0.72f);
			Vector2 normalScale = Vector2.One * footScale;

			for (int i = 0; i < vibOffsets.Length; i++)
			{
				if (stompRoot != null && GodotObject.IsInstanceValid(stompRoot))
				{
					float u = (i + 1) / (float)vibOffsets.Length;
					stompRoot.Position = footPos + vibOffsets[i];
					stompRoot.Scale = squashScale.Lerp(normalScale, u);
				}
				await Cmd.Wait(0.024f, ignoreCombatEnd: true);
			}

			float extraHold = holdSeconds - 0.16f;
			if (extraHold > 0.02f)
			{
				await Cmd.Wait(extraHold, ignoreCombatEnd: true);
			}

			// Stage 5: Pre-lift press & explosive pull-up
			if (stompRoot != null && GodotObject.IsInstanceValid(stompRoot))
			{
				stompRoot.Scale = new Vector2(footScale * 1.14f, footScale * 0.86f);
			}
			await Cmd.Wait(0.045f, ignoreCombatEnd: true);

			if (shadowSprite != null && GodotObject.IsInstanceValid(shadowSprite))
			{
				Tween shOut = shadowSprite.CreateTween();
				shOut.TweenProperty(shadowSprite, "modulate:a", 0f, 0.16);
			}

			if (stompRoot != null && GodotObject.IsInstanceValid(stompRoot))
			{
				stompRoot.Scale = new Vector2(footScale * 0.72f, footScale * 1.32f);
			}

			const int liftSteps = 6;
			Vector2 liftEnd = footPos + new Vector2(0f, -1120f);
			for (int s = 1; s <= liftSteps; s++)
			{
				float t = s / (float)liftSteps;
				if (stompRoot != null && GodotObject.IsInstanceValid(stompRoot))
				{
					stompRoot.Position = footPos.Lerp(liftEnd, t * t);
				}
				await Cmd.Wait(0.024f, ignoreCombatEnd: true);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayMomsFootStompAsync failed: {ex.Message}");
		}
		finally
		{
			if (!impactExecuted)
			{
				try
				{
					await onImpactAsync();
				}
				catch (Exception innerEx)
				{
					Log.Error($"[IsaacPlugin] PlayMomsFootStompAsync fallback impact failed: {innerEx}");
				}
			}
			if (stompRoot != null && GodotObject.IsInstanceValid(stompRoot))
			{
				stompRoot.QueueFree();
			}
			if (shadowSprite != null && GodotObject.IsInstanceValid(shadowSprite))
			{
				shadowSprite.QueueFree();
			}
		}
	}

	private static void SpawnStompShockwaveRing(Control container, Vector2 footPos)
	{
		Texture2D? impactTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_LIGHTBEAM_IMPACT);
		if (impactTex == null || !GodotObject.IsInstanceValid(container))
		{
			return;
		}
		Sprite2D ring = new Sprite2D
		{
			Name = "IsaacMomShockwaveRing",
			Texture = impactTex,
			RegionEnabled = true,
			RegionRect = new Rect2(0, 0, 64, 64),
			Centered = true,
			Position = footPos + new Vector2(0f, 4f),
			Scale = new Vector2(0.8f, 0.5f),
			Modulate = new Color(0.95f, 0.90f, 0.82f, 0.85f),
			ZIndex = 130,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		container.AddChild(ring);

		Tween tw = ring.CreateTween();
		tw.TweenProperty(ring, "scale", new Vector2(2.8f, 1.35f), 0.24).SetEase(Tween.EaseType.Out);
		tw.Parallel().TweenProperty(ring, "modulate:a", 0f, 0.24);
		tw.Finished += () =>
		{
			if (GodotObject.IsInstanceValid(ring))
			{
				ring.QueueFree();
			}
		};
	}

	/// <summary>
	/// 播放原版烟雾/消散动画（1000.015_poof01.anm2，Effect_009_Poof01.png 256x256 Layer 0 帧坐标）。
	/// </summary>
	public static void PlayPoofSmallAtPosition(Vector2 position, Color? tint = null, float scale = 1.6f)
	{
		if (!CanPlayVisualOrAudio())
		{
			return;
		}
		try
		{
			NCombatRoom? room = NCombatRoom.Instance;
			Control? container = room?.CombatVfxContainer;
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.VFX_ISAAC_POOF01);
			if (container == null || !GodotObject.IsInstanceValid(container) || tex == null)
			{
				return;
			}

			Color c = tint ?? Colors.White;
			Rect2[] frames = new Rect2[]
			{
				new Rect2(0, 0, 64, 61),
				new Rect2(64, 0, 64, 61),
				new Rect2(128, 0, 64, 61),
				new Rect2(192, 0, 64, 61),
				new Rect2(0, 61, 64, 80),
				new Rect2(64, 61, 64, 80),
				new Rect2(128, 61, 64, 80),
				new Rect2(192, 61, 64, 80),
				new Rect2(0, 141, 64, 80),
				new Rect2(64, 141, 64, 80),
				new Rect2(128, 141, 64, 80)
			};

			Sprite2D sprite = new Sprite2D
			{
				Name = "IsaacPoofSmallVfx",
				Texture = tex,
				RegionEnabled = true,
				RegionRect = frames[0],
				Centered = true,
				Position = position,
				Scale = Vector2.One * scale,
				Modulate = c,
				ZIndex = 126,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest
			};
			container.AddChild(sprite);

			Tween tw = sprite.CreateTween();
			for (int i = 0; i < frames.Length; i++)
			{
				Rect2 r = frames[i];
				float alpha = i >= 6 ? c.A * (1f - (i - 5) / 6f) : c.A;
				tw.TweenCallback(Callable.From(() =>
				{
					if (GodotObject.IsInstanceValid(sprite))
					{
						sprite.RegionRect = r;
						sprite.Modulate = new Color(c.R, c.G, c.B, alpha);
					}
				}));
				tw.TweenInterval(1.0 / 28.0);
			}
			tw.Finished += () =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.QueueFree();
				}
			};
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayPoofSmallAtPosition failed: {ex.Message}");
		}
	}
}
