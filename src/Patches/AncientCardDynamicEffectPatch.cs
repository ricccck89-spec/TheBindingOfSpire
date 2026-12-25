using System;
using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards;
using BindingOfTheSpire.Cards;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Applies a subtle real-time ancient card shimmer/pulse/ember shader to %AncientPortrait
/// for the 8 BindingOfTheSpire Ancient cards so they feel alive like vanilla STS2 Ancient cards,
/// while keeping each Isaac pixel icon razor-sharp and undistorted (598x842 exact aspect).
/// </summary>
internal static class AncientCardDynamicEffectPatch
{
	private readonly record struct EffectStyle(Color Accent, Color Secondary, float PulseSpeed, float SheenSpeed, float Intensity);

	private const string AncientCardShaderCode = """
shader_type canvas_item;

uniform vec4 accent_color : source_color = vec4(1.0, 0.35, 0.25, 1.0);
uniform vec4 secondary_color : source_color = vec4(1.0, 0.80, 0.45, 1.0);
uniform float pulse_speed = 1.6;
uniform float sheen_speed = 0.22;
uniform float intensity = 0.85;
uniform float phase_offset = 0.0;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 uv = UV;
	vec4 base = texture(TEXTURE, uv);
	float t = TIME + phase_offset;

	// Hero region centered around (0.5, 0.323) corresponding to (299, 272) in 598x842
	vec2 hero_center = vec2(0.5, 0.323);
	vec2 delta = (uv - hero_center) * vec2(1.0, 1.41);
	float dist = length(delta);

	// 1) Slow radiant breathing aura behind the pixel icon
	float breathe = 0.5 + 0.5 * sin(t * pulse_speed);
	float aura_mask = exp(-dist * dist * 9.0) * (0.55 + 0.45 * breathe);

	// 2) Rotating subtle energy ring glint
	float angle = atan(delta.y, delta.x);
	float ring_band = smoothstep(0.032, 0.0, abs(dist - 0.312));
	float ring_wave = 0.5 + 0.5 * sin(angle * 4.0 - t * 1.4);
	float ring_glow = ring_band * pow(ring_wave, 3.0) * 0.65;

	// 3) Diagonal ancient foil sheen sweeping across the card
	float sweep_pos = fract(t * sheen_speed) * 2.2 - 0.6;
	float diag = (uv.x * 0.72 + uv.y * 0.55) - sweep_pos;
	float sheen = exp(-diag * diag * 42.0) * (0.35 + 0.65 * smoothstep(0.95, 0.15, uv.y));

	// 4) Gentle rising luminous embers
	float ember = 0.0;
	for (int i = 0; i < 6; i++) {
		float fi = float(i);
		float x = 0.14 + hash21(vec2(fi, 1.7)) * 0.72;
		float speed = 0.10 + hash21(vec2(fi, 3.1)) * 0.12;
		float y = 1.0 - fract(t * speed + hash21(vec2(fi, 7.3)));
		float sway = sin(t * (1.2 + fi * 0.25) + fi * 2.0) * 0.025;
		vec2 d = (uv - vec2(x + sway, y)) * vec2(1.0, 1.41);
		float fade = smoothstep(0.0, 0.15, y) * smoothstep(0.98, 0.45, y);
		ember += exp(-dot(d, d) * 3600.0) * fade;
	}

	vec3 add_col =
		accent_color.rgb * (aura_mask * 0.16 + ring_glow * 0.55) +
		secondary_color.rgb * (sheen * 0.18 + ember * 0.65);

	// Keep the bottom text area calm so card descriptions stay easy to read
	float text_calm = mix(1.0, 0.45, smoothstep(0.44, 0.56, uv.y));
	COLOR = vec4(base.rgb + add_col * intensity * text_calm, base.a);
}
""";

	private static readonly Dictionary<Type, EffectStyle> Styles = new()
	{
		[typeof(BrimstoneCard)] = new(new Color(1.0f, 0.24f, 0.16f), new Color(1.0f, 0.76f, 0.42f), 1.8f, 0.20f, 0.95f),
		[typeof(MomsKnifeCard)] = new(new Color(0.95f, 0.18f, 0.26f), new Color(0.98f, 0.92f, 0.95f), 1.5f, 0.28f, 0.85f),
		[typeof(CSectionCard)] = new(new Color(0.95f, 0.38f, 0.45f), new Color(1.0f, 0.86f, 0.76f), 1.35f, 0.18f, 0.82f),
		[typeof(IpecacCard)] = new(new Color(0.42f, 0.95f, 0.32f), new Color(0.86f, 1.0f, 0.60f), 1.7f, 0.21f, 0.88f),
		[typeof(DrFetusCard)] = new(new Color(1.0f, 0.58f, 0.18f), new Color(1.0f, 0.92f, 0.64f), 1.6f, 0.23f, 0.88f),
		[typeof(EpicFetusCard)] = new(new Color(1.0f, 0.26f, 0.20f), new Color(1.0f, 0.86f, 0.52f), 1.9f, 0.25f, 0.92f),
		[typeof(TechnologyCard)] = new(new Color(1.0f, 0.24f, 0.28f), new Color(1.0f, 0.84f, 0.82f), 2.1f, 0.30f, 0.90f),
		[typeof(TechXCard)] = new(new Color(0.28f, 0.82f, 1.0f), new Color(0.88f, 0.98f, 1.0f), 2.2f, 0.26f, 0.95f),
		[typeof(SpiritSwordCard)] = new(new Color(0.95f, 0.78f, 0.32f), new Color(1.0f, 0.98f, 0.84f), 1.45f, 0.24f, 0.90f),
	};

	private static Shader? _sharedShader;
	private static readonly Dictionary<Type, ShaderMaterial> MaterialCache = new();

	private static ShaderMaterial GetMaterial(Type cardType, EffectStyle style)
	{
		if (MaterialCache.TryGetValue(cardType, out ShaderMaterial? cached) && GodotObject.IsInstanceValid(cached))
		{
			return cached;
		}

		if (_sharedShader == null || !GodotObject.IsInstanceValid(_sharedShader))
		{
			_sharedShader = new Shader { Code = AncientCardShaderCode };
		}

		ShaderMaterial mat = new() { Shader = _sharedShader };
		mat.SetShaderParameter("accent_color", style.Accent);
		mat.SetShaderParameter("secondary_color", style.Secondary);
		mat.SetShaderParameter("pulse_speed", style.PulseSpeed);
		mat.SetShaderParameter("sheen_speed", style.SheenSpeed);
		mat.SetShaderParameter("intensity", style.Intensity);
		mat.SetShaderParameter("phase_offset", (float)(Math.Abs(cardType.Name.GetHashCode()) % 100) * 0.13f);
		MaterialCache[cardType] = mat;
		return mat;
	}

	[HarmonyPatch(typeof(NCard), nameof(NCard.UpdateVisuals))]
	private static class NCardUpdateVisualsPostfix
	{
		private static void Postfix(NCard __instance, PileType pileType)
		{
			try
			{
				if (!GodotObject.IsInstanceValid(__instance))
				{
					return;
				}

				TextureRect? ancientPortrait = __instance.GetNodeOrNull<TextureRect>("%AncientPortrait");
				if (ancientPortrait == null || !GodotObject.IsInstanceValid(ancientPortrait))
				{
					return;
				}

				Type? modelType = __instance.Model?.GetType();
				if (modelType != null && Styles.TryGetValue(modelType, out EffectStyle style))
				{
					ShaderMaterial mat = GetMaterial(modelType, style);
					if (!ReferenceEquals(ancientPortrait.Material, mat))
					{
						ancientPortrait.Material = mat;
					}
					// Keep exact aspect if container resizes differently on hover/inspect
					ancientPortrait.StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered;
				}
				else if (ancientPortrait.Material is ShaderMaterial sm && ReferenceEquals(sm.Shader, _sharedShader))
				{
					// Clear our shader when a pooled NCard is reused for a non-Isaac card
					ancientPortrait.Material = null;
				}
			}
			catch
			{
				// Never break card rendering due to decorative shader failure
			}
		}
	}
}
