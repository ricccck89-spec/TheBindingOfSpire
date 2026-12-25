using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class DukeAttackFlyVisualNode : Node2D
{
	public IsaacBossAnm2Actor Actor { get; }

	public DukeAttackFlyVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(4.2f, 4.2f);
		Position = new Vector2(0f, -75f);

		Actor = new IsaacBossAnm2Actor("Main", "MainAnimationPlayer");
		AddChild(Actor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/018.000_attack_fly.xml", Actor, "MainAnimationPlayer");
		Actor.PlayAnim("Fly");
	}
}
