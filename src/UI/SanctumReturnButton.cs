using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Hidden placeholder back button kept for NMerchantInventory compatibility.
/// </summary>
public sealed class SanctumReturnButton : NBackButton
{
	public SanctumReturnButton()
	{
		Name = "BackButton";
		Visible = false;
		MouseFilter = MouseFilterEnum.Ignore;
	}
}
