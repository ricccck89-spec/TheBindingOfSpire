using Godot;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Minimal container node for custom modal popup overlays.
/// </summary>
public sealed class ModalOverlayHost : Control
{
	public ModalOverlayHost()
	{
		Name = "PopupPanels";
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;
	}
}
