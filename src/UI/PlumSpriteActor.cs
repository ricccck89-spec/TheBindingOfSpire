using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using BindingOfTheSpire.UI.Vfx;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Baby Plum ANM2 actor with bounce-rush physics and tear bursts (no Godot C# source-gen bindings).
/// </summary>
public sealed class PlumSpriteActor : Control, IAnm2EventReceiver
{
	private sealed class BounceRushState
	{
		public float TargetSpeed = 2400f;
		public float AccelTime = 0.5f;
		public float DecelTime = 1.2f;
		public Vector2 StartPosition;
		public Vector2 Direction;
		public float Speed;
		public Vector2 HalfExtents;
		public int Bounces;
		public bool Returning;
		public float ReturnStartSpeed;
		public float ReturnElapsed;
		public float ParticleCooldown;
	}

	private readonly AnimationPlayer _animationPlayer;
	private readonly Dictionary<string, TaskCompletionSource<object>> _signals = new(StringComparer.Ordinal);
	private BounceRushState? _rush;
	private bool _trackingBody;
	private Vector2 _trackedBodyGlobal;
	private int _loopVoice = -1;
	private SceneTree? _boundTree;

	public bool isPet;
	public AnimationPlayer AnimationPlayer => _animationPlayer;

	public PlumSpriteActor()
	{
		Name = "Control";
		_animationPlayer = new AnimationPlayer { Name = "AnimationPlayer" };
		AddChild(_animationPlayer);
		ResetCompletionSource();

		TreeEntered += BindLoops;
		TreeExiting += OnExiting;
		_animationPlayer.AnimationFinished += OnAnimationFinished;
	}

	private void OnAnimationFinished(StringName animName)
	{
		string name = animName.ToString();
		if (string.Equals(name, "Appear", StringComparison.Ordinal)
			|| string.Equals(name, "Descend", StringComparison.Ordinal)
			|| string.Equals(name, "Attack1", StringComparison.Ordinal)
			|| string.Equals(name, "Attack2", StringComparison.Ordinal)
			|| string.Equals(name, "Attack3End", StringComparison.Ordinal))
		{
			if (_animationPlayer.HasAnimation("Idle"))
			{
				_animationPlayer.Play("Idle");
			}
			Complete("Reset");
		}
	}

	private void BindLoops()
	{
		_boundTree = GetTree();
		if (_boundTree != null)
		{
			_boundTree.ProcessFrame += OnProcessTick;
			_boundTree.PhysicsFrame += OnPhysicsTick;
		}
	}

	private void OnExiting()
	{
		if (_boundTree != null)
		{
			_boundTree.ProcessFrame -= OnProcessTick;
			_boundTree.PhysicsFrame -= OnPhysicsTick;
			_boundTree = null;
		}
		if (_loopVoice >= 0)
		{
			AudioPlaybackService.Instance?.StopLoopSound(_loopVoice);
			_loopVoice = -1;
		}
		foreach (TaskCompletionSource<object> tcs in _signals.Values.Where(s => !s.Task.IsCompleted))
		{
			tcs.TrySetCanceled();
		}
	}

	public void ResetCompletionSource()
	{
		_signals["Reset"] = new TaskCompletionSource<object>();
		_signals["Sound"] = new TaskCompletionSource<object>();
		_signals["Shoot"] = new TaskCompletionSource<object>();
		_signals["Jump"] = new TaskCompletionSource<object>();
		_signals["Explosion"] = new TaskCompletionSource<object>();
		_signals["End"] = new TaskCompletionSource<object>();
	}

	public void OnAnm2Event(string eventName)
	{
		switch (eventName)
		{
			case "Reset": Reset(); break;
			case "Sound": Sound(); break;
			case "Shoot": Shoot(); break;
			case "Jump": Jump(); break;
			case "Explosion": Explosion(); break;
			case "End": End(); break;
		}
	}

	public void Reset()
	{
		_animationPlayer.Play("Idle");
		Complete("Reset");
	}

	public void Sound()
	{
		AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/meat_jumps_0.wav", 0.5f);
		Complete("Sound");
	}

	public void Shoot()
	{
		string cur = _animationPlayer.CurrentAnimation;
		if (!string.Equals(cur, "Death", StringComparison.Ordinal) && !string.Equals(cur, "Leave", StringComparison.Ordinal))
		{
			TaskHelper.RunSafely(EmitTearsForCurrentAnimationAsync());
		}
		else if (string.Equals(cur, "Leave", StringComparison.Ordinal))
		{
			Sprite2D? body = GetNodeOrNull<Sprite2D>("body");
			if (body != null && NCombatRoom.Instance != null)
			{
				Tween tween = NCombatRoom.Instance.CreateTween().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Linear);
				tween.TweenProperty(body, "position:x", body.Position.X + 45f, 1.133);
			}
		}
		Complete("Shoot");
	}

	public void Jump() => Complete("Jump");

	public void Explosion()
	{
		AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/boss_baby_plum_death.wav", 0.5f);
		TaskHelper.RunSafely(EmitTearsForCurrentAnimationAsync());
		Complete("Explosion");
	}

	public void End()
	{
		string cur = _animationPlayer.CurrentAnimation;
		if (string.Equals(cur, "Appear", StringComparison.Ordinal)
			|| string.Equals(cur, "Descend", StringComparison.Ordinal)
			|| string.Equals(cur, "Attack1", StringComparison.Ordinal)
			|| string.Equals(cur, "Attack2", StringComparison.Ordinal)
			|| string.Equals(cur, "Attack3End", StringComparison.Ordinal))
		{
			if (_animationPlayer.HasAnimation("Idle"))
			{
				_animationPlayer.Play("Idle");
			}
			Complete("Reset");
		}
		Complete("End");
	}

	private void Complete(string key)
	{
		if (_signals.TryGetValue(key, out var tcs))
		{
			tcs.TrySetResult(new object());
		}
	}

	public bool IsRushing => _rush != null;

	public async Task WaitUntilSpecificEventTriggered(string eventName, float timeoutSeconds = 0f)
	{
		if (!_signals.ContainsKey(eventName))
		{
			_signals[eventName] = new TaskCompletionSource<object>();
		}
		Task waitTask = _signals[eventName].Task;
		if (timeoutSeconds > 0f)
		{
			await Task.WhenAny(waitTask, Cmd.Wait(timeoutSeconds));
		}
		else
		{
			await waitTask;
		}
		_signals[eventName] = new TaskCompletionSource<object>();
	}

	private void OnPhysicsTick()
	{
		if (_trackingBody && GodotObject.IsInstanceValid(this))
		{
			Sprite2D? body = GetNodeOrNull<Sprite2D>("body");
			if (body != null)
			{
				_trackedBodyGlobal = body.GlobalPosition;
			}
		}
	}

	private void OnProcessTick()
	{
		if (_rush == null || !GodotObject.IsInstanceValid(this))
		{
			return;
		}
		Node2D? root = GetParent()?.GetParent() as Node2D;
		if (root == null)
		{
			_rush = null;
			return;
		}

		float dt = (float)GetProcessDeltaTime();
		_rush.ParticleCooldown -= dt;

		if (_rush.Returning)
		{
			_rush.ReturnElapsed += dt;
			float t = Mathf.Clamp(_rush.ReturnElapsed / _rush.DecelTime, 0f, 1f);
			float spd = _rush.ReturnStartSpeed * (1f - t);
			Vector2 toStart = _rush.StartPosition - root.GlobalPosition;
			Vector2 dir = toStart.Length() > 0.001f ? toStart.Normalized() : Vector2.Zero;
			root.GlobalPosition += dir * spd * dt;
			if (t >= 1f || root.GlobalPosition.DistanceTo(_rush.StartPosition) < 2f)
			{
				root.GlobalPosition = _rush.StartPosition;
				root.Scale = Vector2.One;
				_animationPlayer.Play("Attack3End");
				_rush = null;
				if (_loopVoice >= 0)
				{
					AudioPlaybackService.Instance?.StopLoopSound(_loopVoice);
					_loopVoice = -1;
				}
			}
			return;
		}

		if (_rush.Speed < _rush.TargetSpeed)
		{
			_rush.Speed = Mathf.Min(_rush.TargetSpeed, _rush.Speed + (_rush.TargetSpeed / _rush.AccelTime) * dt);
		}
		root.GlobalPosition += _rush.Direction * _rush.Speed * dt;
		ReflectOnViewportBounds(root);

		if (_rush != null && _rush.ParticleCooldown <= 0f && NCombatRoom.Instance?.CombatVfxContainer != null)
		{
			CrimsonTearEffect tear = CrimsonTearEffect.Create(
				root.GlobalPosition + new Vector2(Rng.Chaotic.NextFloat(-10f, 10f), -98f),
				Rng.Chaotic.NextFloat(0.2f, 4f),
				(-_rush.Direction).Angle() + Rng.Chaotic.NextFloat(-0.5f, 0.5f),
				Rng.Chaotic.NextFloat(0.7f, 2f),
				Rng.Chaotic.NextFloat(0.3f, 2f));
			NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(tear);
			_rush.ParticleCooldown = 0.03f;
		}
	}

	private void ReflectOnViewportBounds(Node2D root)
	{
		if (_rush == null)
		{
			return;
		}
		Rect2 bounds = GetViewport().GetVisibleRect();
		Vector2 pos = root.GlobalPosition;
		Vector2 half = _rush.HalfExtents;
		bool hit = false;

		if (pos.X - half.X < 0f)
		{
			pos.X = half.X;
			_rush.Direction.X = MathF.Abs(_rush.Direction.X);
			root.Scale = Vector2.One;
			_animationPlayer.Play(_rush.Direction.Y > 0f ? "Attack3BackLoop" : "Attack3Loop");
			hit = true;
		}
		else if (pos.X + half.X > bounds.Size.X)
		{
			pos.X = bounds.End.X - half.X;
			_rush.Direction.X = -MathF.Abs(_rush.Direction.X);
			root.Scale = new Vector2(-1f, 1f);
			_animationPlayer.Play("Attack3Loop");
			hit = true;
		}

		if (pos.Y - half.Y < 0f)
		{
			pos.Y = bounds.Position.Y + half.Y;
			_rush.Direction.Y = MathF.Abs(_rush.Direction.Y);
			root.Scale = new Vector2(_rush.Direction.X > 0f ? 1f : -1f, 1f);
			_animationPlayer.Play("Attack3BackLoop");
			hit = true;
		}
		else if (pos.Y + half.Y > bounds.End.Y)
		{
			pos.Y = bounds.End.Y - half.Y;
			_rush.Direction.Y = -MathF.Abs(_rush.Direction.Y);
			root.Scale = new Vector2(_rush.Direction.X > 0f ? 1f : -1f, 1f);
			_animationPlayer.Play("Attack3Loop");
			hit = true;
		}

		if (!hit)
		{
			return;
		}
		root.GlobalPosition = pos;
		_rush.Bounces++;
		if (_rush.Bounces >= 4)
		{
			_rush.Returning = true;
			_rush.ReturnElapsed = 0f;
			_rush.ReturnStartSpeed = _rush.Speed;
		}
	}

	private async Task EmitTearsForCurrentAnimationAsync()
	{
		if (NCombatRoom.Instance?.CombatVfxContainer == null)
		{
			return;
		}
		Sprite2D? body = GetNodeOrNull<Sprite2D>("body");
		Vector2 origin = body?.GlobalPosition ?? GlobalPosition;

		switch (_animationPlayer.CurrentAnimation)
		{
			case "Attack1":
				if (body != null)
				{
					Vector2 startPos = body.Position;
					Vector2 lungePos = startPos + new Vector2(90f * (isPet ? 1f : -1f), -12f);
					Tween tween = NCombatRoom.Instance.CreateTween().SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
					_trackingBody = true;
					_trackedBodyGlobal = body.GlobalPosition;
					tween.TweenProperty(body, "position", lungePos, 0.8);
					tween.TweenProperty(body, "position", startPos + new Vector2(0f, -20f), 0.333);
					for (int i = 0; i < 12; i++)
					{
						NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(
							CrimsonTearEffect.Create(_trackedBodyGlobal, 7f, i * (MathF.PI / 6f), 1f));
						await Cmd.Wait(1f / 15f);
					}
					await tween.AwaitFinished(NCombatRoom.Instance);
					_trackingBody = false;
				}
				break;

			case "Attack2":
				for (int i = 0; i < 12; i++)
				{
					NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(
						CrimsonTearEffect.Create(origin, 7f, i * (MathF.PI / 6f), 1f));
				}
				for (int i = 0; i < 6; i++)
				{
					NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(
						CrimsonTearEffect.Create(origin, 14f, MathF.PI / 3f + i * (MathF.PI / 3f), 1f));
				}
				break;

			case "Attack3":
				Node2D? root = GetParent()?.GetParent() as Node2D;
				_rush = new BounceRushState
				{
					StartPosition = root?.GlobalPosition ?? GlobalPosition,
					HalfExtents = new Vector2(64f, 64f),
					Direction = new Vector2(1f, -1f).Normalized(),
					ParticleCooldown = 0.03f
				};
				_animationPlayer.Play("Attack3Loop");
				_loopVoice = AudioPlaybackService.Instance?.PlaySoundLoop("res://BindingOfTheSpire/audio/sfx/boss_baby_plum_bubble_loop.ogg", 0.5f) ?? -1;
				break;

			case "Death":
				for (int i = 0; i < 12; i++)
				{
					NCombatRoom.Instance.CombatVfxContainer.AddChildSafely(
						CrimsonTearEffect.Create(origin, 7f, i * (MathF.PI / 6f), 1f));
				}
				break;
		}
	}
}
