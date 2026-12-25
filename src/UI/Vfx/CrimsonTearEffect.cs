using System;
using Godot;

namespace BindingOfTheSpire.UI.Vfx;

/// <summary>
/// Pure C# blood tear projectile VFX (no .tscn or Godot C# source-gen bindings required).
/// Travels along a velocity vector for a set duration, then splashes and frees itself.
/// </summary>
public sealed class CrimsonTearEffect : Node2D
{
	private const string SpritePath = "res://BindingOfTheSpire/vfx/effect_003_bloodtear.png";
	private const float SplashDuration = 0.28f;

	private Vector2 _stepVelocity;
	private float _flightRemaining;
	private float _splashElapsed = -1f;
	private Sprite2D _sprite = null!;
	private SceneTree? _boundTree;

	public static CrimsonTearEffect Create(Vector2 initialPosition, float velocity, float angle, float duration, float scale = 1f)
	{
		CrimsonTearEffect node = new CrimsonTearEffect
		{
			Name = "CrimsonTearEffect",
			GlobalPosition = initialPosition,
			Scale = Vector2.One * scale,
			_stepVelocity = new Vector2(velocity * MathF.Cos(angle), velocity * MathF.Sin(angle)),
			_flightRemaining = MathF.Max(0.02f, duration)
		};
		node.BuildVisual();
		node.TreeEntered += node.BindPhysicsLoop;
		node.TreeExiting += node.UnbindPhysicsLoop;
		return node;
	}

	private void BuildVisual()
	{
		Texture2D? tex = ResourceLoader.Exists(SpritePath) ? GD.Load<Texture2D>(SpritePath) : null;
		_sprite = new Sprite2D
		{
			Name = "TearSprite",
			Texture = tex,
			TextureFilter = TextureFilterEnum.Nearest,
			Scale = new Vector2(2.2f, 2.2f)
		};
		if (tex != null && tex.GetWidth() >= 64 && tex.GetHeight() >= 64)
		{
			_sprite.RegionEnabled = true;
			_sprite.RegionRect = new Rect2(0, 0, 64, 64);
		}
		else if (tex == null)
		{
			ColorRect fallback = new ColorRect
			{
				Color = new Color(0.82f, 0.08f, 0.08f, 0.92f),
				Size = new Vector2(18f, 18f),
				Position = new Vector2(-9f, -9f)
			};
			AddChild(fallback);
		}
		AddChild(_sprite);
	}

	private void BindPhysicsLoop()
	{
		_boundTree = GetTree();
		if (_boundTree != null)
		{
			_boundTree.PhysicsFrame += OnPhysicsTick;
		}
	}

	private void UnbindPhysicsLoop()
	{
		if (_boundTree != null)
		{
			_boundTree.PhysicsFrame -= OnPhysicsTick;
			_boundTree = null;
		}
	}

	private void OnPhysicsTick()
	{
		if (!GodotObject.IsInstanceValid(this))
		{
			UnbindPhysicsLoop();
			return;
		}

		float dt = (float)GetPhysicsProcessDeltaTime();
		if (_flightRemaining > 0f)
		{
			_flightRemaining -= dt;
			GlobalPosition += _stepVelocity * (dt * 60f);
			return;
		}

		if (_splashElapsed < 0f)
		{
			_splashElapsed = 0f;
		}
		_splashElapsed += dt;
		float t = Math.Clamp(_splashElapsed / SplashDuration, 0f, 1f);
		if (GodotObject.IsInstanceValid(_sprite))
		{
			float burstScale = 2.2f + t * 1.1f;
			_sprite.Scale = new Vector2(burstScale, burstScale);
			_sprite.Modulate = new Color(1f, 1f, 1f, 1f - t);
		}
		if (t >= 1f)
		{
			UnbindPhysicsLoop();
			QueueFree();
		}
	}
}
