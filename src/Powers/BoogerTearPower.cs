using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Stuck booger tear from Sinus Infection: ticks down for several turns,
/// dealing flat unpowered damage at the end of the affected enemy's turn.
/// </summary>
public class BoogerTearPower : PowerModel
{
	public const decimal TickDamage = 4m;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(TickDamage, ValueProp.Unpowered)
	};

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != base.Owner.Side || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayStatusTearHit(base.Owner, StatusTearKind.Booger);
		await CreatureCmd.Damage(choiceContext, base.Owner, TickDamage, ValueProp.Unpowered, null);
		if (base.Amount > 1)
		{
			await PowerCmd.Decrement(this);
		}
		else if (base.Owner != null && base.Owner.Powers.Contains(this))
		{
			await PowerCmd.Remove(this);
		}
	}
}
