using System;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Consumables.Pills;

/// <summary>
/// Authentic Isaac pill audio and visual presentation helper (reuses only extracted Repentance assets).
/// </summary>
internal static class PillPresentationHelper
{
	private static bool CanPlay()
	{
		return !TestMode.IsOn && !NonInteractiveMode.IsActive;
	}

	public static string ResolveVoiceoverPath(PillEffectId effectId, bool isHorse)
	{
		int id = (int)effectId;
		return isHorse
			? $"res://BindingOfTheSpire/audio/pills/mega/pill_mega_vo_{id:D2}.wav"
			: $"res://BindingOfTheSpire/audio/pills/normal/pill_vo_{id:D2}.wav";
	}

	public static void SchedulePillUseFeedback(
		PillEffectDefinition def,
		bool isHorse,
		Creature? ownerCreature,
		float delaySec,
		string? bannerTextOverride = null)
	{
		if (!CanPlay())
		{
			return;
		}
		if (delaySec > 0f && NGame.Instance?.GetTree() is SceneTree tree)
		{
			SceneTreeTimer timer = tree.CreateTimer(delaySec);
			timer.Timeout += () => PlayPillUseFeedback(def, isHorse, ownerCreature, voiceoverDelaySec: 0f, bannerTextOverride: bannerTextOverride);
			return;
		}
		PlayPillUseFeedback(def, isHorse, ownerCreature, voiceoverDelaySec: 0f, bannerTextOverride: bannerTextOverride);
	}

	public static void PlayPillUseFeedback(
		PillEffectDefinition def,
		bool isHorse,
		Creature? ownerCreature,
		float voiceoverDelaySec = 0f,
		string? bannerTextOverride = null)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			string bannerText = string.IsNullOrWhiteSpace(bannerTextOverride) ? def.EnglishName : bannerTextOverride;
			IsaacBannerOverlay.Show(bannerText);

			string voicePath = ResolveVoiceoverPath(def.Id, isHorse);
			if (voiceoverDelaySec > 0f && NGame.Instance?.GetTree() is SceneTree tree)
			{
				SceneTreeTimer timer = tree.CreateTimer(voiceoverDelaySec);
				timer.Timeout += () => EmbeddedAssetHelper.PlayPckWav(voicePath, linearVolume: 0.78f);
			}
			else
			{
				EmbeddedAssetHelper.PlayPckWav(voicePath, linearVolume: 0.78f);
			}

			if (def.Id == PillEffectId.IFoundPills)
			{
				PlayIFoundPillsFaceVfx(isHorse, ownerCreature);
				return;
			}

			string feedbackWav = def.Polarity == PillPolarity.Negative
				? (isHorse ? AudioClipIds.PILL_THUMBS_DOWN_AMPLIFIED : AudioClipIds.PILL_THUMBS_DOWN)
				: (isHorse ? AudioClipIds.PILL_THUMBS_UP_AMPLIFIED : AudioClipIds.PILL_THUMBS_UP);
			EmbeddedAssetHelper.PlayEmbeddedWav(feedbackWav, linearVolume: 0.50f);

			switch (def.Id)
			{
			case PillEffectId.BadGas:
			case PillEffectId.XLax:
			case PillEffectId.SomethingsWrong:
				if (isHorse)
				{
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.PILL_FART_MEGA, 0.70f);
				}
				else
				{
					RelicPresentationHelper.PlayPckSfxVariant(
						new[] { AudioClipIds.FART_1, AudioClipIds.FART_2, AudioClipIds.FART_3, AudioClipIds.FART_4, AudioClipIds.FART_5 },
						0.60f);
				}
				if (ownerCreature != null && CombatManager.Instance.IsInProgress)
				{
					RelicPresentationHelper.PlayFartCloudVfx(ownerCreature, def.Id == PillEffectId.BadGas ? new Color(0.55f, 0.95f, 0.40f, 1f) : new Color(0.65f, 0.50f, 0.35f, 1f));
				}
				break;
			case PillEffectId.ExplosiveDiarrhea:
			case PillEffectId.Horf:
				RelicPresentationHelper.PlayEmbeddedSfxVariant(RelicPresentationHelper.ExplosionWavs, 0.72f);
				if (ownerCreature != null && CombatManager.Instance.IsInProgress)
				{
					RelicPresentationHelper.PlayExplosionVfx(ownerCreature);
				}
				break;
			case PillEffectId.Telepills:
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_TELEPORT, 0.75f);
				break;
			case PillEffectId.FullHealth:
			case PillEffectId.Hematemesis:
				RelicPresentationHelper.PlayPckSfx(AudioClipIds.VAMP, 0.60f);
				break;
			case PillEffectId.HealthUp:
			case PillEffectId.Puberty:
				RelicPresentationHelper.PlayPckSfx(AudioClipIds.POWER_UP_SPEWER, 0.60f);
				break;
			case PillEffectId.BallsOfSteel:
			case PillEffectId.PowerPill:
			case PillEffectId.FeelsLikeImWalkingOnSunshine:
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.65f);
				break;
			case PillEffectId.FortyEightHourEnergy:
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.65f);
				break;
			case PillEffectId.InfestedExclamation:
			case PillEffectId.InfestedQuestion:
			case PillEffectId.FriendsTillTheEnd:
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.65f);
				break;
			case PillEffectId.RetroVision:
				PlayRetroVisionOverlay();
				break;
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PillPresentationHelper.PlayPillUseFeedback failed for {def.Key}: {ex.Message}");
		}
	}

	public static void PlayIFoundPillsFaceVfx(bool isHorse, Creature? ownerCreature)
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			Texture2D? tex = EmbeddedAssetHelper.LoadTexture(
				isHorse ? AudioClipIds.VFX_PILL_I_FOUND_HORSE_PILLS : AudioClipIds.VFX_PILL_I_FOUND_PILLS);
			if (tex == null)
			{
				return;
			}
			Node? host = NCombatRoom.Instance?.CombatVfxContainer ?? (Node?)NGame.Instance;
			if (host == null || !GodotObject.IsInstanceValid(host))
			{
				return;
			}
			Vector2 spawnPos;
			if (ownerCreature != null && CombatManager.Instance.IsInProgress)
			{
				NCreature? cNode = NCombatRoom.Instance?.GetCreatureNode(ownerCreature);
				spawnPos = (cNode?.VfxSpawnPosition ?? new Vector2(960f, 540f)) + new Vector2(0f, -90f);
			}
			else
			{
				Vector2 vp = NGame.Instance?.GetViewport()?.GetVisibleRect().Size ?? new Vector2(1920f, 1080f);
				spawnPos = vp * 0.5f;
			}

			Sprite2D sprite = new Sprite2D
			{
				Texture = tex,
				TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
				Position = spawnPos,
				Scale = Vector2.One * (isHorse ? 1.5f : 1.25f),
				ZIndex = 200
			};
			host.AddChild(sprite);

			Tween tween = sprite.CreateTween();
			tween.TweenProperty(sprite, "position:y", spawnPos.Y - 40f, 1.15).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
			tween.Parallel().TweenProperty(sprite, "modulate:a", 0f, 1.15).SetDelay(0.35);
			tween.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(sprite))
				{
					sprite.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayIFoundPillsFaceVfx failed: {ex.Message}");
		}
	}

	public static void PlayRetroVisionOverlay()
	{
		if (!CanPlay())
		{
			return;
		}
		try
		{
			Node? root = NGame.Instance;
			if (root == null || !GodotObject.IsInstanceValid(root))
			{
				return;
			}
			CanvasLayer layer = new CanvasLayer { Layer = 120 };
			ColorRect rect = new ColorRect
			{
				AnchorLeft = 0f,
				AnchorTop = 0f,
				AnchorRight = 1f,
				AnchorBottom = 1f,
				MouseFilter = Control.MouseFilterEnum.Ignore,
				Color = new Color(1f, 1f, 1f, 1f)
			};

			Shader shader = new Shader
			{
				Code = @"
shader_type canvas_item;
uniform sampler2D SCREEN_TEXTURE : hint_screen_texture, filter_nearest;
uniform float pixel_size : hint_range(1.0, 24.0) = 8.0;
uniform float color_levels : hint_range(2.0, 32.0) = 6.0;
uniform float intensity : hint_range(0.0, 1.0) = 1.0;

void fragment() {
	vec2 screen_size = vec2(textureSize(SCREEN_TEXTURE, 0));
	vec2 grid = max(vec2(1.0), screen_size / max(1.0, pixel_size * intensity + (1.0 - intensity)));
	vec2 puv = (floor(SCREEN_UV * grid) + 0.5) / grid;
	vec4 col = texture(SCREEN_TEXTURE, mix(SCREEN_UV, puv, intensity));
	vec3 poster = floor(col.rgb * color_levels + 0.5) / color_levels;
	float scan = 0.92 + 0.08 * sin(SCREEN_UV.y * screen_size.y * 1.5);
	COLOR = vec4(mix(col.rgb, poster * scan, intensity * 0.85), 1.0);
}
"
			};
			ShaderMaterial mat = new ShaderMaterial { Shader = shader };
			mat.SetShaderParameter("pixel_size", 9.0f);
			mat.SetShaderParameter("color_levels", 6.0f);
			mat.SetShaderParameter("intensity", 1.0f);
			rect.Material = mat;
			layer.AddChild(rect);
			root.AddChild(layer);

			Tween tween = layer.CreateTween();
			tween.TweenMethod(Callable.From<float>(v =>
			{
				if (GodotObject.IsInstanceValid(mat))
				{
					mat.SetShaderParameter("intensity", v);
				}
			}), 1.0f, 0.0f, 1.2).SetDelay(1.3);
			tween.TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(layer))
				{
					layer.QueueFree();
				}
			}));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] PlayRetroVisionOverlay failed: {ex.Message}");
		}
	}
}
