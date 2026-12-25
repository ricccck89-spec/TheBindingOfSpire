using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// XIII - Death?: Heals the owner whenever an enemy dies during combat.
/// </summary>
public class TarotDeathReversedPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (creature != null && creature.IsEnemy && !wasRemovalPrevented && base.Owner != null && base.Owner.IsAlive && base.Amount > 0)
		{
			Flash();
			await CreatureCmd.Heal(base.Owner, base.Amount);
		}
	}
}
