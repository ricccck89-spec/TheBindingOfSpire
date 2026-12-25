using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// XV - The Devil: Deals delayed HP loss (clamped at 1 HP) at the end of combat.
/// </summary>
public class TarotDevilDebtPower : PowerModel
{
	private bool _resolved;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		if (_resolved || base.Owner == null || !base.Owner.IsAlive || base.Amount <= 0)
		{
			return;
		}
		_resolved = true;
		decimal targetHp = Math.Max(1m, base.Owner.CurrentHp - base.Amount);
		if (targetHp < base.Owner.CurrentHp)
		{
			Flash();
			await CreatureCmd.SetCurrentHp(base.Owner, targetHp);
		}
	}
}
