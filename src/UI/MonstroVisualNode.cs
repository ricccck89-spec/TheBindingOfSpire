using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class MonstroVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public MonstroVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(4.6f, 4.6f);
		Position = new Vector2(0f, -32f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/020.000_monstro.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Appear");
	}
}
