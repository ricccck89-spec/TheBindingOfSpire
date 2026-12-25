using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Godot Control host for Dogma's Anm2 animations (TV, Phase 1 Fetus, Phase 2 Angel).
/// Receives ANM2 triggers through IAnm2EventReceiver without Godot C# source-gen bindings.
/// </summary>
public sealed class DogmaAnm2Actor : Control, IAnm2EventReceiver
{
	private readonly Dictionary<string, TaskCompletionSource<object>> _completionSources = new(StringComparer.Ordinal);

	public AnimationPlayer? AnimationPlayer { get; set; }

	public DogmaAnm2Actor()
	{
		TreeExiting += () =>
		{
			foreach (TaskCompletionSource<object> tcs in _completionSources.Values.Where(s => !s.Task.IsCompleted))
			{
				tcs.TrySetCanceled();
			}
		};
	}

	public void PlayAnim(string animName)
	{
		if (AnimationPlayer != null && GodotObject.IsInstanceValid(AnimationPlayer) && AnimationPlayer.HasAnimation(animName))
		{
			AnimationPlayer.Play(animName);
		}
	}

	public void ResetEvents()
	{
		_completionSources["Shoot"] = new TaskCompletionSource<object>();
		_completionSources["Sound"] = new TaskCompletionSource<object>();
		_completionSources["Splat"] = new TaskCompletionSource<object>();
		_completionSources["BloodStart"] = new TaskCompletionSource<object>();
		_completionSources["BloodStop"] = new TaskCompletionSource<object>();
		_completionSources["End"] = new TaskCompletionSource<object>();
	}

	public void OnAnm2Event(string eventName)
	{
		if (_completionSources.TryGetValue(eventName, out TaskCompletionSource<object>? tcs))
		{
			tcs.TrySetResult(new object());
		}
	}

	public void Shoot() => OnAnm2Event("Shoot");
	public void Sound() => OnAnm2Event("Sound");
	public void Splat() => OnAnm2Event("Splat");
	public void BloodStart() => OnAnm2Event("BloodStart");
	public void BloodStop() => OnAnm2Event("BloodStop");
	public void End() => OnAnm2Event("End");
}
