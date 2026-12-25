using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class SongstressSpriteActor : Control, IAnm2EventReceiver
{
	private readonly AnimationPlayer _animationPlayer;
	private readonly Dictionary<string, TaskCompletionSource<object>> _signals = new(StringComparer.Ordinal);

	public AnimationPlayer AnimationPlayer => _animationPlayer;

	public SongstressSpriteActor()
	{
		Name = "Main";
		_animationPlayer = new AnimationPlayer { Name = "MainAnimationPlayer" };
		AddChild(_animationPlayer);
		ResetCompletionSource();

		TreeExiting += () =>
		{
			foreach (TaskCompletionSource<object> tcs in _signals.Values.Where(s => !s.Task.IsCompleted))
			{
				tcs.TrySetCanceled();
			}
		};
		_animationPlayer.AnimationFinished += _ => OnAnm2Event("End");
	}

	public void ResetCompletionSource()
	{
		_signals["Explosion"] = new TaskCompletionSource<object>();
		_signals["Sound"] = new TaskCompletionSource<object>();
		_signals["Shoot"] = new TaskCompletionSource<object>();
		_signals["End"] = new TaskCompletionSource<object>();
	}

	public void OnAnm2Event(string eventName)
	{
		if (_signals.TryGetValue(eventName, out var tcs))
		{
			tcs.TrySetResult(new object());
		}
	}

	public async Task WaitUntilSpecificEventTriggered(string eventName, float timeoutSeconds = 3.5f)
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

	public void Explosion() => OnAnm2Event("Explosion");
	public void Sound() => OnAnm2Event("Sound");
	public void Shoot() => OnAnm2Event("Shoot");
	public void End() => OnAnm2Event("End");
}
