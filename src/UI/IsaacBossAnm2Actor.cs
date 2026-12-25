using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Reusable pure C# ANM2 actor dispatching triggers via IAnm2EventReceiver with safe timeouts.
/// </summary>
public class IsaacBossAnm2Actor : Control, IAnm2EventReceiver
{
	private readonly AnimationPlayer _animationPlayer;
	private readonly Dictionary<string, TaskCompletionSource<object>> _signals = new(StringComparer.Ordinal);
	private readonly Action<string>? _eventCallback;

	public AnimationPlayer AnimationPlayer => _animationPlayer;

	public IsaacBossAnm2Actor(string actorName = "Main", string animPlayerName = "AnimationPlayer", Action<string>? eventCallback = null)
	{
		Name = actorName;
		_eventCallback = eventCallback;
		_animationPlayer = new AnimationPlayer { Name = animPlayerName };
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
		_signals["Step"] = new TaskCompletionSource<object>();
		_signals["Explosion"] = new TaskCompletionSource<object>();
		_signals["Sound"] = new TaskCompletionSource<object>();
		_signals["Shoot"] = new TaskCompletionSource<object>();
		_signals["Jump"] = new TaskCompletionSource<object>();
		_signals["Land"] = new TaskCompletionSource<object>();
		_signals["BloodStart"] = new TaskCompletionSource<object>();
		_signals["End"] = new TaskCompletionSource<object>();
	}

	public void OnAnm2Event(string eventName)
	{
		_eventCallback?.Invoke(eventName);
		if (_signals.TryGetValue(eventName, out TaskCompletionSource<object>? tcs))
		{
			tcs.TrySetResult(new object());
		}
	}

	public void PlayAnim(string clipName)
	{
		if (GodotObject.IsInstanceValid(_animationPlayer) && _animationPlayer.HasAnimation(clipName))
		{
			_animationPlayer.Play(clipName);
		}
	}

	public async Task WaitUntilSpecificEventTriggered(string eventName, float timeoutSeconds = 2.5f)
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
}
