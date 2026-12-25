using System.Threading.Tasks;
using BindingOfTheSpire.Monsters;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Phase 1 guardian power on Dogma: intercepts lethal damage once to shatter the TV,
/// purge Static cards, grant "Living in the Light", and transition into Angel Phase 2.
/// </summary>
public class DogmaBroadcastPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	public override bool ShouldPowerBeRemovedAfterOwnerDeath()
	{
		return false;
	}

	public override bool ShouldDie(Creature creature)
	{
		if (creature == base.Owner && base.Owner.Monster is Dogma dogma && !dogma.IsPhase2)
		{
			return false;
		}
		return true;
	}

	public override async Task AfterPreventingDeath(Creature creature)
	{
		if (creature == base.Owner && base.Owner.Monster is Dogma dogma && !dogma.IsPhase2)
		{
			Flash();
			await dogma.TransitionToPhase2Async(this);
		}
	}
}
