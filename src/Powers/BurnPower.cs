using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Independent Isaac Burn debuff inspired by Hextech Mayhem's Burn mechanics.
/// Deals max(stacks, floor(currentHp * stacks / 100)) damage, then decays by ceil(stacks * 10%).
/// </summary>
public class BurnPower : PowerModel
{
	private const decimal StackDecayPercent = 0.1m;
	private static int _activeDamageDepth;

	public static bool IsResolvingDamage => _activeDamageDepth > 0;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (base.Owner == null || base.Owner.Side == CombatSide.Enemy || side != base.Owner.Side)
		{
			return;
		}
		await ResolveBurnAsync(new ThrowingPlayerChoiceContext(), blockable: false);
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (base.Owner == null || base.Owner.Side != CombatSide.Enemy || side != base.Owner.Side)
		{
			return;
		}
		await ResolveBurnAsync(choiceContext, blockable: true);
	}

	private async Task ResolveBurnAsync(PlayerChoiceContext choiceContext, bool blockable)
	{
		if (base.Owner == null || base.Amount <= 0 || !base.Owner.IsAlive)
		{
			return;
		}

		int stacks = base.Amount;
		int hpLoss = CalculateHpLoss(base.Owner.CurrentHp, stacks);
		int stackLoss = CalculateStackLoss(stacks);

		Flash();
		IsaacAttackVfx.PlayFlameJet(base.Owner, base.Owner, blueSoulFlame: false);

		ValueProp props = ValueProp.Unpowered;
		if (!blockable)
		{
			props |= ValueProp.Unblockable;
		}

		_activeDamageDepth++;
		try
		{
			await CreatureCmd.Damage(choiceContext, base.Owner, hpLoss, props, null, null);
		}
		finally
		{
			_activeDamageDepth--;
		}

		if (base.Owner.IsAlive)
		{
			if (stackLoss >= stacks)
			{
				await PowerCmd.Remove(this);
			}
			else
			{
				await PowerCmd.ModifyAmount(choiceContext, this, -stackLoss, null, null, silent: true);
			}
		}
		else
		{
			await Cmd.CustomScaledWait(0.1f, 0.25f);
		}
	}

	public static int CalculateHpLoss(int currentHp, int stacks)
	{
		if (currentHp <= 0 || stacks <= 0)
		{
			return 0;
		}
		decimal pct = Math.Floor((decimal)currentHp * stacks / 100m);
		int pctInt = Math.Max(1, (int)Math.Min(pct, 999999999m));
		return Math.Max(stacks, pctInt);
	}

	public static int CalculateStackLoss(int stacks)
	{
		if (stacks <= 0)
		{
			return 0;
		}
		return Math.Max(1, (int)Math.Ceiling(stacks * StackDecayPercent));
	}
}
