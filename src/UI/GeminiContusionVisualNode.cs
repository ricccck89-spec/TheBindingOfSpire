using Godot;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.UI;

public sealed class GeminiContusionVisualNode : Node2D
{
	public IsaacBossAnm2Actor BodyActor { get; }
	public IsaacBossAnm2Actor HeadActor { get; }

	public GeminiContusionVisualNode()
	{
		Name = "Visuals";
		TextureFilter = TextureFilterEnum.Nearest;
		Scale = new Vector2(5.2f, 5.2f);
		Position = new Vector2(0f, -48f);

		BodyActor = new IsaacBossAnm2Actor("Body", "BodyAnimationPlayer");
		AddChild(BodyActor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/079.000_gemini.xml", BodyActor, "BodyAnimationPlayer");
		BodyActor.PlayAnim("Idle");

		HeadActor = new IsaacBossAnm2Actor("Head", "HeadAnimationPlayer");
		AddChild(HeadActor);
		IsaacAnm2Loader.LoadAnimatedActor("res://BindingOfTheSpire/monsters/079.000_gemini.xml", HeadActor, "HeadAnimationPlayer");
		HeadActor.PlayAnim("IdleHead");
	}
}
