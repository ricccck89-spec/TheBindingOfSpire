using System;
using System.Collections.Generic;
using Godot;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Controls Dogma's authentic Repentance TV-static shader (ported from coloroffset_dogma.fs),
/// dynamic cord/chain linking TV to orbiting Phase 1 fetus, Phase 2 levitation &amp; dash offset,
/// and hit-flash / glitch / shatter-spark hit reactions.
/// </summary>
public class DogmaVisualController : Node2D
{
	private SceneTree? _boundTree;

	public DogmaVisualController()
	{
		Ready += () => _Ready();
		TreeEntered += () =>
		{
			_boundTree = GetTree();
			if (_boundTree != null)
			{
				_boundTree.ProcessFrame += OnFrameTick;
			}
		};
		TreeExiting += () =>
		{
			if (_boundTree != null)
			{
				_boundTree.ProcessFrame -= OnFrameTick;
				_boundTree = null;
			}
		};
	}

	private void OnFrameTick()
	{
		if (GodotObject.IsInstanceValid(this))
		{
			_Process(GetProcessDeltaTime());
		}
	}

	// Ported directly from Isaac Repentance's resources/shaders/coloroffset_dogma.fs:
	// - Pure blue pixels (B > R == G) -> animated pixelated simplex TV static noise
	// - Pure green pixels (G > R == B) -> high-frequency flickering pure white glow
	// - Saves vertex modulate via varying (in Godot 4, fragment COLOR already includes TEXTURE!)
	private const string DogmaStaticShaderCode = @"
shader_type canvas_item;

uniform float glitch_strength : hint_range(0.0, 3.0) = 0.08;
uniform float hit_flash : hint_range(0.0, 1.0) = 0.0;
uniform float pixel_step : hint_range(1.0, 8.0) = 3.0;

varying vec4 v_modulate;

void vertex() {
	v_modulate = COLOR;
}

vec3 mod289_3(vec3 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec2 mod289_2(vec2 x) { return x - floor(x * (1.0 / 289.0)) * 289.0; }
vec3 permute(vec3 x) { return mod289_3(((x * 34.0) + 1.0) * x); }

float snoise(vec2 v) {
	vec4 C = vec4(0.211324865405187, 0.366025403784439, -0.577350269189626, 0.024390243902439);
	vec2 i = floor(v + dot(v, C.yy));
	vec2 x0 = v - i + dot(i, C.xx);
	vec2 i1 = (x0.x > x0.y) ? vec2(1.0, 0.0) : vec2(0.0, 1.0);
	vec4 x12 = x0.xyxy + C.xxzz;
	x12.xy -= i1;
	i = mod289_2(i);
	vec3 p = permute(permute(i.y + vec3(0.0, i1.y, 1.0)) + i.x + vec3(0.0, i1.x, 1.0));
	vec3 m = max(0.5 - vec3(dot(x0, x0), dot(x12.xy, x12.xy), dot(x12.zw, x12.zw)), 0.0);
	m = m * m;
	m = m * m;
	vec3 x = 2.0 * fract(p * C.www) - 1.0;
	vec3 h = abs(x) - 0.5;
	vec3 ox = floor(x + 0.5);
	vec3 a0 = x - ox;
	m *= 1.79284291400159 - 0.85373472095314 * (a0 * a0 + h * h);
	vec3 g = vec3(0.0);
	g.x = a0.x * x0.x + h.x * x0.y;
	g.yz = a0.yz * x12.xz + h.yz * x12.yw;
	return 130.0 * dot(m, g);
}

void fragment() {
	vec2 uv = UV;
	float t = floor(TIME * 24.0) * 0.0416667;
	float row_noise = snoise(vec2(t * 40.0, floor(FRAGCOORD.y / 3.0) * 0.45));
	float tear = step(0.68, abs(row_noise)) * row_noise * glitch_strength * 0.012;
	uv.x += tear;

	vec4 col = texture(TEXTURE, uv);
	if (col.a <= 0.01) {
		discard;
	}

	// Blue channel mask -> animated monochrome CRT TV static
	if (abs(col.r - col.g) < 0.10 && col.b > col.r + 0.05) {
		vec2 snapped = floor(FRAGCOORD.xy / pixel_step) * pixel_step;
		float n = snoise(snapped * 0.38 + vec2(t * 950.0, -t * 730.0));
		float static_luma = clamp(n * 0.58 + 0.52, 0.05, 1.0);
		float luma = mix(static_luma * col.b, col.b, clamp(col.r / max(col.b, 0.001), 0.0, 1.0));
		float scan = mix(0.84, 1.0, step(0.5, fract(FRAGCOORD.y * 0.25)));
		col.rgb = vec3(luma * scan);
	}
	// Green channel mask -> flickering bright eye/halo highlight
	else if (abs(col.r - col.b) < 0.10 && col.g > col.r + 0.05) {
		float flick = mix(0.80, 1.0, step(0.0, snoise(vec2(t * 140.0, 3.7))));
		float luma = clamp(col.g * flick + 0.18, 0.0, 1.0);
		col.rgb = vec3(luma);
	}

	col *= v_modulate;
	if (hit_flash > 0.001) {
		vec3 flash_col = mix(vec3(1.0, 0.92, 0.92), vec3(1.0, 0.28, 0.28), 0.28);
		col.rgb = mix(col.rgb, flash_col, hit_flash * 0.85);
	}
	COLOR = col;
}
";

	private const string PureStaticShaderCode = @"
shader_type canvas_item;

uniform float pixel_step : hint_range(1.0, 8.0) = 3.0;
uniform float brightness : hint_range(0.5, 2.0) = 1.15;

float hash21(vec2 p) {
	p = fract(p * vec2(123.34, 456.21));
	p += dot(p, p + 45.32);
	return fract(p.x * p.y);
}

void fragment() {
	vec2 snapped = floor(FRAGCOORD.xy / pixel_step);
	float t = floor(TIME * 30.0);
	float n = hash21(snapped + vec2(t * 17.3, t * 31.7));
	float scan = mix(0.82, 1.0, step(0.5, fract(FRAGCOORD.y * 0.25)));
	float luma = clamp((n * 0.85 + 0.15) * brightness * scan, 0.0, 1.0);
	COLOR = vec4(vec3(luma) * COLOR.rgb, COLOR.a);
}
";

	private static Shader? _dogmaShader;
	private static Shader? _pureStaticShader;

	private ShaderMaterial? _spriteMaterial;
	private ShaderMaterial? _cordMaterial;

	private Node2D? _tvPivot;
	private Node2D? _fetusPivot;
	private Node2D? _angelPivot;

	private DogmaAnm2Actor? _tvActor;
	private DogmaAnm2Actor? _fetusActor;
	private DogmaAnm2Actor? _angelActor;

	private Node2D? _cordRoot;
	private Line2D? _cordOutline;
	private Line2D? _cordInner;
	private readonly List<Polygon2D> _chainLinks = new List<Polygon2D>();

	private bool _isPhase2;
	private bool _attackFocus;
	private float _time;
	private float _hitFlash;
	private float _glitchBoost;
	private float _shakeTimer;
	private float _shakeMagnitude;
	private Vector2 _basePosition;
	private Vector2 _fetusCurrentPos = new Vector2(-42f, -12f);
	private Vector2 _dashOffset = Vector2.Zero;
	private readonly Random _rng = new Random();

	private static readonly Vector2 TvBasePos = new Vector2(18f, 38f);
	private static readonly Vector2 TvAnchorLocal = new Vector2(18f, 26f);

	public static ShaderMaterial CreateDogmaSpriteMaterial()
	{
		if (_dogmaShader == null || !GodotObject.IsInstanceValid(_dogmaShader))
		{
			_dogmaShader = new Shader { Code = DogmaStaticShaderCode };
		}
		ShaderMaterial mat = new ShaderMaterial { Shader = _dogmaShader };
		mat.SetShaderParameter("glitch_strength", 0.08f);
		mat.SetShaderParameter("hit_flash", 0.0f);
		mat.SetShaderParameter("pixel_step", 3.0f);
		return mat;
	}

	public static ShaderMaterial CreatePureStaticMaterial(float pixelStep = 3.0f, float brightness = 1.15f)
	{
		if (_pureStaticShader == null || !GodotObject.IsInstanceValid(_pureStaticShader))
		{
			_pureStaticShader = new Shader { Code = PureStaticShaderCode };
		}
		ShaderMaterial mat = new ShaderMaterial { Shader = _pureStaticShader };
		mat.SetShaderParameter("pixel_step", pixelStep);
		mat.SetShaderParameter("brightness", brightness);
		return mat;
	}

	public override void _Ready()
	{
		_basePosition = Position;
		SetProcess(true);
	}

	public void AttachActors(
		Node2D tvPivot,
		Node2D fetusPivot,
		Node2D angelPivot,
		DogmaAnm2Actor tvActor,
		DogmaAnm2Actor fetusActor,
		DogmaAnm2Actor angelActor)
	{
		_tvPivot = tvPivot;
		_fetusPivot = fetusPivot;
		_angelPivot = angelPivot;
		_tvActor = tvActor;
		_fetusActor = fetusActor;
		_angelActor = angelActor;
		_basePosition = Position;

		_spriteMaterial = CreateDogmaSpriteMaterial();
		_cordMaterial = CreatePureStaticMaterial(pixelStep: 2.5f, brightness: 1.05f);

		// Move outer pivots so Anm2 RootAnimation .:position / .:scale / .:visible tracks never overwrite them!
		_tvPivot.Position = TvBasePos;
		_tvPivot.ZIndex = 2;
		_tvPivot.Visible = true;

		_fetusPivot.Position = _fetusCurrentPos;
		_fetusPivot.Scale = new Vector2(-1f, 1f); // Face left toward players
		_fetusPivot.ZIndex = 4;
		_fetusPivot.Visible = true;

		_angelPivot.Position = new Vector2(0f, 6f);
		_angelPivot.Scale = new Vector2(0.92f, 0.92f);
		_angelPivot.ZIndex = 5;
		_angelPivot.Visible = false; // Phase 2 only!

		ApplyMaterialRecursive(_tvActor, _spriteMaterial, isTv: true);
		ApplyMaterialRecursive(_fetusActor, _spriteMaterial, isTv: false);
		ApplyMaterialRecursive(_angelActor, _spriteMaterial, isTv: false);

		BuildDynamicCord();
	}

	public void RevealAngelHideFetus()
	{
		if (_fetusPivot != null && GodotObject.IsInstanceValid(_fetusPivot))
		{
			_fetusPivot.Visible = false;
		}
		if (_fetusActor?.AnimationPlayer != null && GodotObject.IsInstanceValid(_fetusActor.AnimationPlayer))
		{
			_fetusActor.AnimationPlayer.Stop();
		}
		if (_angelPivot != null && GodotObject.IsInstanceValid(_angelPivot))
		{
			_angelPivot.Visible = true;
		}
	}

	public void SetAttackFocus(bool active)
	{
		_attackFocus = active;
		if (active)
		{
			_glitchBoost = Math.Max(_glitchBoost, 0.85f);
		}
	}

	public void SetPhase2Mode()
	{
		_isPhase2 = true;
		_attackFocus = false;
		_glitchBoost = 2.2f;
		_hitFlash = 0.85f;
		if (_cordRoot != null && GodotObject.IsInstanceValid(_cordRoot))
		{
			_cordRoot.Visible = false;
		}
	}

	public void SetDashOffset(Vector2 offset)
	{
		_dashOffset = offset;
	}

	public Vector2 GetActiveBodyGlobalPosition()
	{
		if (_isPhase2 && _angelPivot != null && GodotObject.IsInstanceValid(_angelPivot))
		{
			return _angelPivot.GlobalPosition + new Vector2(0f, -18f);
		}
		if (_fetusPivot != null && GodotObject.IsInstanceValid(_fetusPivot))
		{
			return _fetusPivot.GlobalPosition + new Vector2(0f, -14f);
		}
		return GlobalPosition;
	}

	public Vector2 GetTvGlobalPosition()
	{
		if (_tvPivot != null && GodotObject.IsInstanceValid(_tvPivot))
		{
			return _tvPivot.GlobalPosition;
		}
		return GlobalPosition;
	}

	public void TriggerHitReaction(int totalDamage)
	{
		_hitFlash = 1.0f;
		_glitchBoost = Math.Clamp(1.1f + totalDamage * 0.04f, 1.1f, 2.5f);
		_shakeTimer = 0.22f;
		_shakeMagnitude = Math.Clamp(6f + totalDamage * 0.18f, 6f, 16f);
		SpawnHitSparks();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		_time += dt;

		// Decay hit flash & glitch boost
		if (_hitFlash > 0f)
		{
			_hitFlash = Math.Max(0f, _hitFlash - dt * 5.2f);
		}
		if (_glitchBoost > 0f)
		{
			_glitchBoost = Math.Max(0f, _glitchBoost - dt * 6.5f);
		}
		if (_spriteMaterial != null && GodotObject.IsInstanceValid(_spriteMaterial))
		{
			float ambientGlitch = _isPhase2 ? 0.14f : 0.10f;
			// Occasional subtle micro-glitch pulse like an old CRT
			if (Mathf.Sin(_time * 11.3f) > 0.96f)
			{
				ambientGlitch += 0.35f;
			}
			_spriteMaterial.SetShaderParameter("glitch_strength", ambientGlitch + _glitchBoost);
			_spriteMaterial.SetShaderParameter("hit_flash", _hitFlash);
		}

		// Hitshake + dash offset on Visuals container
		Vector2 shakeOffset = Vector2.Zero;
		if (_shakeTimer > 0f)
		{
			_shakeTimer = Math.Max(0f, _shakeTimer - dt);
			float k = _shakeTimer / 0.22f;
			shakeOffset = new Vector2(
				((float)_rng.NextDouble() * 2f - 1f) * _shakeMagnitude * k,
				((float)_rng.NextDouble() * 2f - 1f) * _shakeMagnitude * 0.65f * k);
		}
		Position = _basePosition + shakeOffset + _dashOffset;

		if (!_isPhase2)
		{
			UpdatePhase1OrbitAndCord(dt);
		}
		else
		{
			UpdatePhase2Float();
		}
	}

	private void UpdatePhase1OrbitAndCord(float dt)
	{
		if (_fetusPivot == null || !GodotObject.IsInstanceValid(_fetusPivot))
		{
			return;
		}

		// True 3D-feel orbit around the TV! Sweeps in front of and behind the TV on a tilted ellipse.
		float angle = _time * 1.95f;
		float depthSin = Mathf.Sin(angle); // > 0 in front of TV, < 0 behind TV
		Vector2 targetPos;
		float targetScaleMag;
		int targetZ;

		if (_attackFocus)
		{
			// Swing directly in front-left of TV to fire at players
			targetPos = TvAnchorLocal + new Vector2(-58f, -26f + Mathf.Sin(_time * 6.0f) * 4f);
			targetScaleMag = 1.06f;
			targetZ = 4;
		}
		else
		{
			float orbitX = TvAnchorLocal.X + Mathf.Cos(angle) * 62f;
			float orbitY = TvAnchorLocal.Y - 26f + depthSin * 26f;
			targetPos = new Vector2(orbitX, orbitY);
			targetScaleMag = 1.0f + depthSin * 0.10f;
			targetZ = depthSin >= 0f ? 4 : 0; // Pass behind TV (Z=2) and in front of TV!
		}

		float lerpFactor = Math.Clamp(dt * 7.5f, 0f, 1f);
		_fetusCurrentPos = _fetusCurrentPos.Lerp(targetPos, lerpFactor);
		_fetusPivot.Position = _fetusCurrentPos;
		_fetusPivot.Scale = new Vector2(-targetScaleMag, targetScaleMag);
		_fetusPivot.ZIndex = targetZ;
		_fetusPivot.RotationDegrees = Mathf.Cos(angle) * 7.5f;

		// Update dynamic TV leash / chain points from TV screen center to Dogma's body
		if (_cordOutline != null && _cordInner != null && GodotObject.IsInstanceValid(_cordOutline))
		{
			if (_cordRoot != null && GodotObject.IsInstanceValid(_cordRoot))
			{
				_cordRoot.ZIndex = targetZ >= 4 ? 3 : 1;
			}
			Vector2 start = TvAnchorLocal;
			Vector2 end = _fetusCurrentPos + new Vector2(2f, -4f);
			const int segments = 14;
			Vector2[] pts = new Vector2[segments + 1];
			Vector2 chord = end - start;
			float dist = chord.Length();
			float slack = Math.Clamp(20f - dist * 0.12f, 4f, 18f);

			for (int i = 0; i <= segments; i++)
			{
				float u = (float)i / segments;
				Vector2 p = start.Lerp(end, u);
				float arch = 4f * u * (1f - u);
				p.Y += arch * slack;
				p.X += Mathf.Sin(_time * 9.0f + u * 8.0f) * arch * 2.0f;
				p.Y += Mathf.Cos(_time * 11.5f + u * 6.5f) * arch * 1.5f;
				pts[i] = p;
			}
			_cordOutline.Points = pts;
			_cordInner.Points = pts;

			for (int i = 0; i < _chainLinks.Count; i++)
			{
				Polygon2D link = _chainLinks[i];
				if (!GodotObject.IsInstanceValid(link))
				{
					continue;
				}
				int segIdx = Math.Clamp((i + 1) * 2, 1, segments - 1);
				link.Position = pts[segIdx];
				Vector2 tangent = pts[segIdx + 1] - pts[segIdx - 1];
				link.Rotation = tangent.Angle();
			}
		}
	}

	private void UpdatePhase2Float()
	{
		if (_angelPivot == null || !GodotObject.IsInstanceValid(_angelPivot))
		{
			return;
		}
		float hoverY = 6f + Mathf.Sin(_time * 2.6f) * 10f;
		float hoverX = Mathf.Cos(_time * 1.3f) * 8f;
		_angelPivot.Position = new Vector2(hoverX, hoverY);
		_angelPivot.RotationDegrees = Mathf.Sin(_time * 1.8f) * 3.0f;
	}

	private void BuildDynamicCord()
	{
		_cordRoot = new Node2D { Name = "DogmaCord" };
		AddChild(_cordRoot);
		// Place cord right between TV (child 0) and Fetus (child 1)
		if (_tvActor != null && _tvActor.GetParent() == this)
		{
			MoveChild(_cordRoot, _tvActor.GetIndex() + 1);
		}

		_cordOutline = new Line2D
		{
			Width = 6.2f,
			DefaultColor = new Color(0.05f, 0.05f, 0.07f, 0.96f),
			JointMode = Line2D.LineJointMode.Round,
			BeginCapMode = Line2D.LineCapMode.Round,
			EndCapMode = Line2D.LineCapMode.Round
		};
		_cordRoot.AddChild(_cordOutline);

		_cordInner = new Line2D
		{
			Width = 3.2f,
			DefaultColor = Colors.White,
			Material = _cordMaterial,
			JointMode = Line2D.LineJointMode.Round,
			BeginCapMode = Line2D.LineCapMode.Round,
			EndCapMode = Line2D.LineCapMode.Round
		};
		_cordRoot.AddChild(_cordInner);

		_chainLinks.Clear();
		Vector2[] diamond = new Vector2[]
		{
			new Vector2(-4.2f, 0f),
			new Vector2(0f, -2.8f),
			new Vector2(4.2f, 0f),
			new Vector2(0f, 2.8f)
		};
		for (int i = 0; i < 6; i++)
		{
			Polygon2D link = new Polygon2D
			{
				Polygon = diamond,
				Color = new Color(0.92f, 0.94f, 1.0f, 0.95f),
				Material = _cordMaterial
			};
			_cordRoot.AddChild(link);
			_chainLinks.Add(link);
		}
	}

	private void SpawnHitSparks()
	{
		try
		{
			Vector2 localCenter = _isPhase2
				? (_angelPivot?.Position ?? Vector2.Zero) + new Vector2(0f, -8f)
				: _fetusCurrentPos + new Vector2(0f, -6f);

			Node2D burst = new Node2D
			{
				Position = localCenter,
				ZIndex = 20
			};
			AddChild(burst);

			// White static cross flash
			Polygon2D flash = new Polygon2D
			{
				Polygon = new Vector2[]
				{
					new Vector2(-18f, -2f), new Vector2(-2f, -2f), new Vector2(-2f, -18f),
					new Vector2(2f, -18f), new Vector2(2f, -2f), new Vector2(18f, -2f),
					new Vector2(18f, 2f), new Vector2(2f, 2f), new Vector2(2f, 18f),
					new Vector2(-2f, 18f), new Vector2(-2f, 2f), new Vector2(-18f, 2f)
				},
				Color = new Color(1f, 1f, 1f, 0.95f)
			};
			burst.AddChild(flash);

			Tween tw = burst.CreateTween().SetParallel();
			tw.TweenProperty(flash, "scale", new Vector2(1.7f, 1.7f), 0.16f);
			tw.TweenProperty(flash, "modulate:a", 0f, 0.16f);

			// 10 static pixel fragments flying outward
			for (int i = 0; i < 10; i++)
			{
				float angle = (float)(_rng.NextDouble() * Math.PI * 2.0);
				float speed = 26f + (float)_rng.NextDouble() * 44f;
				float size = 2.5f + (float)_rng.NextDouble() * 3.5f;
				float shade = _rng.Next(2) == 0 ? 0.95f : 0.12f;

				Polygon2D chip = new Polygon2D
				{
					Polygon = new Vector2[]
					{
						new Vector2(-size, -size), new Vector2(size, -size),
						new Vector2(size, size), new Vector2(-size, size)
					},
					Color = new Color(shade, shade, shade, 1f)
				};
				burst.AddChild(chip);

				Vector2 dest = new Vector2(Mathf.Cos(angle) * speed, Mathf.Sin(angle) * speed);
				float dur = 0.22f + (float)_rng.NextDouble() * 0.14f;
				tw.TweenProperty(chip, "position", dest, dur).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
				tw.TweenProperty(chip, "rotation_degrees", (float)(_rng.NextDouble() * 240.0 - 120.0), dur);
				tw.TweenProperty(chip, "modulate:a", 0f, dur);
			}

			tw.Chain().TweenCallback(Callable.From(() =>
			{
				if (GodotObject.IsInstanceValid(burst))
				{
					burst.QueueFree();
				}
			}));
		}
		catch
		{
			// Non-critical visual feedback
		}
	}

	private static void ApplyMaterialRecursive(Node node, ShaderMaterial material, bool isTv)
	{
		if (node is Sprite2D sprite)
		{
			string texPath = sprite.Texture?.ResourcePath ?? string.Empty;
			bool isTvLight = isTv && (texPath.Contains("tv_light", StringComparison.OrdinalIgnoreCase)
				|| sprite.Name.ToString().Contains("light", StringComparison.OrdinalIgnoreCase));

			if (isTvLight)
			{
				sprite.Material = new CanvasItemMaterial
				{
					BlendMode = CanvasItemMaterial.BlendModeEnum.Add
				};
				sprite.SelfModulate = new Color(0.85f, 0.92f, 1.0f, 0.20f);
			}
			else
			{
				sprite.Material = material;
			}
		}

		foreach (Node child in node.GetChildren())
		{
			ApplyMaterialRecursive(child, material, isTv);
		}
	}
}
