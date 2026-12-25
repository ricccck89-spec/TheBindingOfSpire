using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Purple Cultist minion visuals node for The Heretic.
/// </summary>
public sealed class HereticCultistVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public HereticCultistVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(3.0f, 3.0f);
		Position = new Vector2(0f, -45f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/885.000_cultist.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Idle");
	}
}
