using Godot;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Recolors STS2's NHyperbeamVfx into a pulsing crimson Brimstone blood laser
/// using a procedural inline Godot 4 shader (no external .tres shader material required).
/// </summary>
public static class BeamBurstOverlay
{
	private const string BloodBeamShaderCode = @"
shader_type canvas_item;
render_mode blend_add;

uniform vec4 core_color : source_color = vec4(1.0, 0.14, 0.14, 1.0);
uniform vec4 edge_color : source_color = vec4(0.55, 0.0, 0.06, 1.0);
uniform float pulse_speed = 18.0;

void fragment() {
    float edge_dist = abs(UV.y - 0.5) * 2.0;
    float wave = 0.85 + 0.15 * sin(TIME * pulse_speed - UV.x * 24.0);
    float core = smoothstep(0.95, 0.12, edge_dist);
    vec4 col = mix(edge_color, core_color, core) * wave;
    col.a *= smoothstep(1.0, 0.65, edge_dist) * COLOR.a;
    COLOR = col;
}
";

	private static Shader? _cachedShader;

	public static void Create(NHyperbeamVfx vfx)
	{
		if (vfx == null || !GodotObject.IsInstanceValid(vfx))
		{
			return;
		}
		TintAnticipationPhase(vfx);
		TintBeamPhase(vfx);
		TintImpactPhase(vfx);
	}

	private static ShaderMaterial BuildBloodBeamMaterial()
	{
		_cachedShader ??= new Shader { Code = BloodBeamShaderCode };
		return new ShaderMaterial { Shader = _cachedShader };
	}

	private static void TryTint(Node root, string path, Color? modulate, Color? selfModulate)
	{
		if (root.GetNodeOrNull<CanvasItem>(path) is not CanvasItem item)
		{
			return;
		}
		if (modulate.HasValue)
		{
			item.Modulate = modulate.Value;
		}
		if (selfModulate.HasValue)
		{
			item.SelfModulate = selfModulate.Value;
		}
	}

	private static void TintAnticipationPhase(NHyperbeamVfx vfx)
	{
		Color brightRed = new Color(1f, 0.05f, 0.05f);
		Color crimsonCore = new Color(1f, 0.18f, 0.22f);
		Color speckRed = new Color(0.96f, 0.16f, 0.14f);

		TryTint(vfx, "anticipation/vfx_common_ray", brightRed, null);
		TryTint(vfx, "anticipation/vfx_hyperbeam_core", brightRed, crimsonCore);
		TryTint(vfx, "anticipation/vfx_common_specks", null, speckRed);
		TryTint(vfx, "anticipation/vfx_common_ring_polar_b_1", null, new Color(0.75f, 0.05f, 0.04f));
		TryTint(vfx, "anticipation/vfx_common_ring_polar_b_2", null, new Color(0.94f, 0.18f, 0.18f));
		TryTint(vfx, "anticipation/vfx_common_glow", null, speckRed);
		TryTint(vfx, "anticipation/vfx_hyperbeam_laser_anticipation", new Color(1f, 0.28f, 0.26f), brightRed);
	}

	private static void TintBeamPhase(NHyperbeamVfx vfx)
	{
		Line2D? mainBeam = vfx.GetNodeOrNull<Line2D>("laser/vfx_hyperbeam_laser_line");
		if (mainBeam != null)
		{
			mainBeam.Material = BuildBloodBeamMaterial();
			mainBeam.Modulate = new Color(0.75f, 0.02f, 0.1f);
			mainBeam.SelfModulate = new Color(1f, 0.08f, 0.08f);

			Line2D innerCore = new Line2D
			{
				Name = "brimstone_inner_core",
				ZIndex = 2,
				Modulate = new Color(1f, 0.08f, 0.22f),
				Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Mix },
				Points = new Vector2[]
				{
					new(0f, 0f), new(60f, 0f), new(180f, 0f),
					new(420f, 4f), new(820f, 10f), new(1420f, -9f), new(2000f, 0f)
				},
				Width = 96f,
				WidthCurve = mainBeam.WidthCurve,
				Gradient = mainBeam.Gradient
			};
			Node laserParent = vfx.GetNode("laser");
			laserParent.AddChild(innerCore);
			laserParent.MoveChild(innerCore, 1);
		}

		Color crimsonCore = new Color(1f, 0.18f, 0.22f);
		Color speckRed = new Color(0.96f, 0.16f, 0.14f);
		TryTint(vfx, "laser/vfx_hyperbeam_core", new Color(1f, 0f, 0f), crimsonCore);
		TryTint(vfx, "laser/vfx_common_hit_flare", new Color(1f, 0f, 0.18f), null);
		TryTint(vfx, "laser/vfx_common_hit_flare_transparent", new Color(1f, 0f, 0f), new Color(1f, 0f, 0f));
		TryTint(vfx, "laser/vfx_common_specks_burst", null, speckRed);
		TryTint(vfx, "laser/vfx_common_specks_continuous", null, speckRed);
		TryTint(vfx, "laser/vfx_common_specks_right", null, speckRed);
		TryTint(vfx, "laser/vfx_common_ring_polar_a", null, new Color(0.76f, 0.05f, 0.04f));
		TryTint(vfx, "laser/vfx_common_glow", null, speckRed);
	}

	private static void TintImpactPhase(NHyperbeamVfx vfx)
	{
		Color impactRed = new Color(1f, 0.2f, 0.2f);
		Color speckRed = new Color(0.96f, 0.16f, 0.14f);
		TryTint(vfx, "end/vfx_dagger_impact_core_right", null, impactRed);
		TryTint(vfx, "end/vfx_dagger_impact_core_left", null, impactRed);
		TryTint(vfx, "end/vfx_hyperbeam_laser_end", new Color(1f, 0.28f, 0.26f), new Color(1f, 0f, 0f));
		TryTint(vfx, "end/vfx_common_ring_polar_b_1", null, new Color(0.75f, 0.05f, 0.04f));
		TryTint(vfx, "end/vfx_common_ring_polar_b_2", null, new Color(0.93f, 0.18f, 0.18f));
		TryTint(vfx, "end/vfx_common_specks_burst", null, speckRed);
		TryTint(vfx, "end/vfx_common_specks_right", null, speckRed);
		TryTint(vfx, "end/vfx_common_glow", null, speckRed);
	}
}
