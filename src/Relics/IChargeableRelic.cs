using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Hooks;

namespace BindingOfTheSpire.Relics;

public abstract class IChargeableRelic : RelicModel
{
	protected int _currentCharge = 6;

	public override bool ShowCounter => true;

	public virtual int CurrentCharge { get; set; }

	public void IncreaseCharge(int amount)
	{
		int maxCharge = (int)DynamicVars["Charge"].PreviewValue;
		if (_currentCharge >= maxCharge)
		{
			return;
		}

		_currentCharge = Math.Min(_currentCharge + amount, maxCharge);
		InvokeDisplayAmountChanged();
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		int chargeGain = room?.RoomType switch
		{
			RoomType.Boss => 3,
			RoomType.Elite => 2,
			_ => 1
		};
		int before = _currentCharge;
		IncreaseCharge(chargeGain);
		if (chargeGain > 1 && _currentCharge > before)
		{
			Flash();
		}
		return Task.CompletedTask;
	}

	public void ConsumeCharge()
	{
		Flash();
		int chargeCost = (int)DynamicVars["Charge"].BaseValue;
		_currentCharge -= chargeCost;
		InvokeDisplayAmountChanged();

		foreach (AbstractModel listener in Owner.RunState.IterateHookListeners(Owner.Creature.CombatState))
		{
			if (listener is IChargeSpentListener afterConsumeCharge)
			{
				afterConsumeCharge.OnAfterConsumeCharge(this, chargeCost);
			}
		}
	}

	public void RefreshCounter()
	{
		InvokeDisplayAmountChanged();
	}
}
