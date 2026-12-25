using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

public class TheBombMonsterPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(40m, ValueProp.Unpowered)
	];

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != Owner.Side)
		{
			return;
		}

		if (Amount > 1)
		{
			await PowerCmd.Decrement(this);
			return;
		}

		Flash();
		await Cmd.CustomScaledWait(0.2f, 0.4f);

		foreach (Creature playerCreature in CombatState.Players.Select(player => player.Creature).Where(creature => creature.IsAlive))
		{
			NCombatRoom.Instance?.CombatVfxContainer?.AddChildSafely(NFireSmokePuffVfx.Create(playerCreature));
		}

		await Cmd.CustomScaledWait(0.2f, 0.4f);

		IEnumerable<Creature> alivePlayers = CombatState.Players
			.Select(player => player.Creature)
			.Where(creature => creature.IsAlive);
		await CreatureCmd.Damage(choiceContext, alivePlayers, DynamicVars.Damage, Owner);
		await PowerCmd.Remove(this);
	}
}
