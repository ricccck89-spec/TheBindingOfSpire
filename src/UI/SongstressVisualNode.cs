using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Siren boss visuals node wrapping SongstressSpriteActor and SongstressSkullActor.
/// </summary>
public sealed class SongstressVisualNode : Node2D
{
	public SongstressVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(2.6f, 2.6f);
		Position = new Vector2(0f, -155f);

		SongstressSpriteActor mainActor = new SongstressSpriteActor { Name = "Main" };
		AddChild(mainActor);

		SongstressSkullActor skullActor = new SongstressSkullActor { Name = "Skull", Visible = false };
		AddChild(skullActor);

		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/904.000_siren.xml", mainActor, "MainAnimationPlayer");
	}
}
