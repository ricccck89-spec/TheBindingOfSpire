using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Tears Down / Paralysis: Draw N fewer cards at the beginning of your next turn.
/// </summary>
public sealed class PillTearsDownPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player != base.Owner.Player || base.AmountOnTurnStart == 0)
		{
			return count;
		}
		return Math.Max(0m, count - base.Amount);
	}

	public override async Task AfterModifyingHandDraw()
	{
		await PowerCmd.Remove(this);
	}
}
