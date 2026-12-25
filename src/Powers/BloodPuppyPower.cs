using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Pets;

namespace BindingOfTheSpire.Powers;

public class BloodPuppyPower : PowerModel
{
	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	private BloodPuppyPet? Pet => Owner?.Monster as BloodPuppyPet;

	public override bool ShouldAllowTargeting(Creature target)
	{
		return target != Owner || Pet is { CurrentStage: >= 2 };
	}

	public override bool ShouldAllowHitting(Creature creature) => true;

	public override bool ShouldDie(Creature creature)
	{
		return !(creature == Owner && Pet is { CurrentStage: >= 2 } && Owner.CurrentHp <= 0);
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (creature == Owner && Pet is { CurrentStage: >= 2 } && Owner.CurrentHp <= 0)
		{
			Pet.ResetToStageOne();
			await CreatureCmd.SetCurrentHp(Owner, Pet.MinInitialHp);
		}
	}
}
