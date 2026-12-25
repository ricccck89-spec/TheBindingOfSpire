using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Monsters;

namespace BindingOfTheSpire.Powers;

public class FlySwarmShieldPower : PowerModel
{
	public const int DefaultBlockPerFly = 4;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Enemy || Owner == null || !Owner.IsAlive)
		{
			return;
		}

		int aliveFlies = Owner.CombatState.Enemies.Count(e => e.IsAlive && e.Monster is DukeAttackFly);
		if (aliveFlies <= 0)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner, aliveFlies * Amount, ValueProp.Unpowered, null);
	}
}
