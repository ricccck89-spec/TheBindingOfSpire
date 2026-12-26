using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Monsters;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Siren's orbiting escort shield: each living Siren Helper reduces damage taken by Siren by 15%
/// (up to 45% with 3 helpers) and grants Siren 4 Block at end of enemy turn.
/// </summary>
public class SirenEscortWardPower : PowerModel
{
	public const int ReductionPerHelperPercent = 15;
	public const int BlockPerHelper = 4;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("PercentPerHelper", ReductionPerHelperPercent),
		new IntVar("BlockPerHelper", BlockPerHelper)
	];

	private int CountAliveHelpers()
	{
		if (Owner?.CombatState == null)
		{
			return 0;
		}

		return Owner.CombatState.Enemies.Count(e => e.IsAlive && e.Monster is SirenHelper);
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (target != Owner || !Owner.IsAlive)
		{
			return 1m;
		}

		int helpers = Math.Min(3, CountAliveHelpers());
		if (helpers <= 0)
		{
			return 1m;
		}

		return Math.Max(0.25m, 1m - helpers * (ReductionPerHelperPercent / 100m));
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Enemy || Owner == null || !Owner.IsAlive)
		{
			return;
		}

		int helpers = CountAliveHelpers();
		if (helpers > 0)
		{
			Flash();
			await CreatureCmd.GainBlock(Owner, helpers * BlockPerHelper, ValueProp.Unpowered, null);
		}
	}
}
