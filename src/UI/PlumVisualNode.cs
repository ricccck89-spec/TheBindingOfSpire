using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Baby Plum boss/pet visuals node wrapping PlumSpriteActor.
/// </summary>
public sealed class PlumVisualNode : Node2D
{
	private readonly PlumSpriteActor _actor;

	public PlumVisualNode(float scale = 3.6f, float offsetY = -190f)
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(scale, scale);
		Position = new Vector2(0f, offsetY);

		_actor = new PlumSpriteActor { Name = "Control" };
		AddChild(_actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/908.000_baby plum.xml", _actor);
	}

	public void SetPet(bool on)
	{
		_actor.isPet = on;
	}
}
