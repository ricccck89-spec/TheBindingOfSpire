using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class SongstressSkullActor : Control, IAnm2EventReceiver
{
	private readonly AnimationPlayer _animationPlayer;

	public AnimationPlayer AnimationPlayer => _animationPlayer;

	public SongstressSkullActor()
	{
		Name = "Skull";
		Visible = false;
		_animationPlayer = new AnimationPlayer { Name = "SkullAnimationPlayer" };
		AddChild(_animationPlayer);
	}

	public void OnAnm2Event(string eventName) { }
	public void Sound() { }
}
