using System.Threading.Tasks;
using BindingOfTheSpire.Monsters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Dogma Phase 2 Holy Light charge marker: if Dogma's Block is broken before firing,
/// the Holy Light beam is interrupted and Dogma is stunned for 1 turn.
/// </summary>
public class DogmaHolyChargePower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature breaker)
	{
		if (target == base.Owner && base.Owner.IsAlive && base.Owner.Monster is Dogma dogma)
		{
			Flash();
			await dogma.InterruptHolyLightAsync(this);
		}
	}
}
