using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Amnesia: Hides enemy intents for N turns (2 turns).
/// </summary>
public sealed class PillAmnesiaPower : PowerModel
{
	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		PillAmnesiaIntentPatch.RefreshAllEnemyIntentVisibility();
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		PillAmnesiaIntentPatch.RefreshAllEnemyIntentVisibility();
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			await PowerCmd.Decrement(this);
			PillAmnesiaIntentPatch.RefreshAllEnemyIntentVisibility();
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		PillAmnesiaIntentPatch.RefreshAllEnemyIntentVisibility();
		return Task.CompletedTask;
	}
}
