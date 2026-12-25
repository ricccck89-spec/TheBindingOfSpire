using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

public class ReversedStarPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1)
	];

	public override decimal ModifyHandDraw(Player player, decimal cardsToDraw)
	{
		return player == Owner.Player ? cardsToDraw - Amount : cardsToDraw;
	}

	public override async Task AfterEnergyReset(Player player)
	{
		if (player == Owner.Player)
		{
			await PlayerCmd.LoseEnergy(Amount, player);
		}
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != CombatSide.Enemy)
		{
			await PowerCmd.Remove(this);
		}
	}
}
