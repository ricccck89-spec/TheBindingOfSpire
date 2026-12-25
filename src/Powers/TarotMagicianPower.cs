using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// I - The Magician: Attack cards deal bonus damage and home in on the lowest-HP enemy for the rest of combat.
/// </summary>
public class TarotMagicianPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 0m;
		}
		return base.Amount;
	}

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.Attacker != base.Owner
			|| command.ModelSource is not CardModel card
			|| card.Type != CardType.Attack
			|| (!command.IsSingleTargeted && !command.IsRandomlyTargeted))
		{
			return Task.CompletedTask;
		}
		ICombatState? combatState = base.Owner?.CombatState;
		if (combatState == null)
		{
			return Task.CompletedTask;
		}
		Creature? lowestHpEnemy = combatState.HittableEnemies
			.Where((Creature e) => e.IsAlive)
			.OrderBy((Creature e) => e.CurrentHp)
			.FirstOrDefault();
		if (lowestHpEnemy != null)
		{
			AccessTools.Field(typeof(AttackCommand), "_singleTarget")?.SetValue(command, lowestHpEnemy);
			if (command.IsRandomlyTargeted)
			{
				AccessTools.PropertySetter(typeof(AttackCommand), "IsRandomlyTargeted")?.Invoke(command, new object[] { false });
				AccessTools.Field(typeof(AttackCommand), "_combatState")?.SetValue(command, null);
				AccessTools.PropertySetter(typeof(AttackCommand), "TargetSide")?.Invoke(command, new object[] { lowestHpEnemy.Side });
			}
			Flash();
		}
		return Task.CompletedTask;
	}
}
