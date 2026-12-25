using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace BindingOfTheSpire.DynamicVars;

public sealed class RelicChargeVar : DynamicVar
{
	public const string Key = "Charge";

	public RelicChargeVar(decimal initialCharge)
		: base(Key, initialCharge)
	{
		PreviewValue = initialCharge;
	}
}
