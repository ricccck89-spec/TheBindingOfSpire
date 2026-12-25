using System;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Soul of Lazarus: Prevents the first fatal hit this combat, healing 30% Max HP and gaining 20 Block.
/// </summary>
public sealed class SoulOfLazarusPower : PowerModel
{
	private bool _handlingDeath;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override bool ShouldDieLate(Creature creature)
	{
		return creature != base.Owner || _handlingDeath || base.Amount <= 0;
	}

	public override async Task AfterPreventingDeath(Creature creature)
	{
		if (creature != base.Owner || _handlingDeath || base.Amount <= 0)
		{
			return;
		}
		_handlingDeath = true;
		try
		{
			Flash();
			RelicPresentationHelper.PlayPckSfx(AudioClipIds.ONE_UP_THEREMIN, 0.7f);
			decimal healAmount = Math.Max(1m, Math.Ceiling(creature.MaxHp * 0.30m));
			await CreatureCmd.Heal(creature, healAmount);
			await CreatureCmd.GainBlock(creature, 20m, ValueProp.Unpowered, null);
			await PowerCmd.Decrement(this);
		}
		finally
		{
			_handlingDeath = false;
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_handlingDeath = false;
		return Task.CompletedTask;
	}
}
