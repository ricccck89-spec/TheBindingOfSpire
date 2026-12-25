using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Heretic boss visuals node wrapping IsaacBossAnm2Actor.
/// </summary>
public sealed class HereticVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public HereticVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(3.8f, 3.8f);
		Position = new Vector2(0f, -40f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/905.000_heretic.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Idle");
	}
}
