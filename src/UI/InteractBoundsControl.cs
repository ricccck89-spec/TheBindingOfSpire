using MegaCrit.Sts2.Core.Nodes.GodotExtensions;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Clickable hitbox control for Devil/Angel Room relic pedestals.
/// </summary>
public sealed class InteractBoundsControl : NClickableControl
{
	public InteractBoundsControl()
	{
		Name = "Hitbox";
		MouseFilter = MouseFilterEnum.Stop;
		FocusMode = FocusModeEnum.All;
	}
}
