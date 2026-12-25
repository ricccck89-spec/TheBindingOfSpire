using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Hooks;

public interface IChargeSpentListener
{
	void OnAfterConsumeCharge(IChargeableRelic chargeableRelic, int charge);
}
