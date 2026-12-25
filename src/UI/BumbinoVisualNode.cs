using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Bumbino boss visuals node wrapping IsaacBossAnm2Actor.
/// </summary>
public sealed class BumbinoVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public BumbinoVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(3.8f, 3.8f);
		Position = new Vector2(0f, -65f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/916.000_bumbino.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Idle");
	}
}
