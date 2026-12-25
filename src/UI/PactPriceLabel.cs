using Godot;
using MegaCrit.Sts2.addons.mega_text;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Styled price label for Devil Room Max HP costs.
/// </summary>
public sealed class PactPriceLabel : MegaLabel
{
	public PactPriceLabel()
	{
		Name = "CostLabel";
		Font? font = ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres", "Font", ResourceLoader.CacheMode.Reuse);
		if (font != null)
		{
			AddThemeFontOverride("font", font);
		}
		AddThemeFontSizeOverride("font_size", 39);
		HorizontalAlignment = HorizontalAlignment.Left;
		VerticalAlignment = VerticalAlignment.Center;
		MouseFilter = MouseFilterEnum.Ignore;
	}
}
