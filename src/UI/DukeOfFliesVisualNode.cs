using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class DukeOfFliesVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public DukeOfFliesVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(4.6f, 4.6f);
		Position = new Vector2(0f, -110f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/067.000_duke_of_flies.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Walk");
	}
}
