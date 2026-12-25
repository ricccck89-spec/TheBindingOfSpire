using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Soul of Samson: Every 5 HP lost in combat grants 1 Strength (up to 5 triggers per stack).
/// </summary>
public sealed class SoulOfSamsonPower : PowerModel
{
	private int _accumulatedLoss;

	private int _triggersUsed;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target != base.Owner || !base.Owner.IsAlive || result.UnblockedDamage <= 0)
		{
			return;
		}
		int maxTriggers = 5 * Math.Max(1, base.Amount);
		if (_triggersUsed >= maxTriggers)
		{
			return;
		}
		_accumulatedLoss += result.UnblockedDamage;
		int pending = 0;
		while (_accumulatedLoss >= 5 && _triggersUsed + pending < maxTriggers)
		{
			_accumulatedLoss -= 5;
			pending++;
		}
		if (pending > 0)
		{
			_triggersUsed += pending;
			Flash();
			await PowerCmd.Apply<StrengthPower>(choiceContext, base.Owner, pending, base.Owner, null);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_accumulatedLoss = 0;
		_triggersUsed = 0;
		return Task.CompletedTask;
	}
}
