using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// XI - Strength: Tracks temporary Max HP granted for this combat and reverts it when combat ends.
/// </summary>
public class TarotTempMaxHpPower : PowerModel
{
	private bool _reverted;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (_reverted || base.Owner == null || base.Amount <= 0)
		{
			return;
		}
		_reverted = true;
		decimal targetMax = Math.Max(1m, base.Owner.MaxHp - base.Amount);
		await CreatureCmd.SetMaxHp(base.Owner, targetMax);
		if (base.Owner.IsAlive && base.Owner.CurrentHp > base.Owner.MaxHp)
		{
			await CreatureCmd.SetCurrentHp(base.Owner, Math.Max(1m, base.Owner.MaxHp));
		}
	}
}
