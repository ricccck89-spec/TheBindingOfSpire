using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Persistent homing fetus launched by C Section. Orbits the target enemy visually,
/// lunges to bite at the end of every player turn, and automatically transfers to
/// another living enemy when its current host dies before the duration expires.
/// </summary>
public class CSectionFetusPower : PowerModel
{
	public int FetusCount { get; set; } = 1;

	public decimal FetusDamage { get; set; } = 10m;

	public Player? SourcePlayer { get; set; }

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(10m, ValueProp.Unblockable | ValueProp.Unpowered)
	};

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (applier?.Player != null && SourcePlayer == null)
		{
			SourcePlayer = applier.Player;
		}
		if (base.Owner != null && base.Owner.IsAlive)
		{
			IsaacAttackVfx.AttachOrbitingFetusVisual(base.Owner, FetusCount);
		}
		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || base.Owner == null || base.Owner.IsDead)
		{
			return;
		}
		Flash();
		int bites = FetusCount > 0 ? FetusCount : 1;
		for (int i = 0; i < bites; i++)
		{
			if (base.Owner.IsDead)
			{
				break;
			}
			IsaacAttackVfx.PulseOrbitingFetusAttack(base.Owner);
			await CreatureCmd.Damage(choiceContext, base.Owner, FetusDamage, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}

		if (base.Owner.IsAlive)
		{
			if (base.Amount > 1)
			{
				await PowerCmd.Decrement(this);
			}
			else if (base.Owner.Powers.Contains(this))
			{
				await PowerCmd.Remove(this);
			}
		}
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (creature != base.Owner || wasRemovalPrevented)
		{
			return;
		}
		IsaacAttackVfx.DetachOrbitingFetusVisual(creature);
		if (base.Amount <= 0 || base.CombatState == null)
		{
			return;
		}
		Creature? nextEnemy = base.CombatState.HittableEnemies.FirstOrDefault(e => e.IsAlive && e != creature);
		if (nextEnemy == null)
		{
			return;
		}
		IsaacAttackVfx.PlayCSectionFetusTransfer(creature, nextEnemy);
		CSectionFetusPower? existing = nextEnemy.GetPower<CSectionFetusPower>();
		if (existing != null)
		{
			existing.FetusCount += FetusCount;
			if (FetusDamage > existing.FetusDamage)
			{
				existing.FetusDamage = FetusDamage;
			}
			await PowerCmd.Apply<CSectionFetusPower>(choiceContext, nextEnemy, base.Amount, SourcePlayer?.Creature, null);
			IsaacAttackVfx.AttachOrbitingFetusVisual(nextEnemy, existing.FetusCount);
		}
		else
		{
			CSectionFetusPower transferred = (CSectionFetusPower)ModelDb.Power<CSectionFetusPower>().ToMutable();
			transferred.FetusCount = FetusCount;
			transferred.FetusDamage = FetusDamage;
			transferred.SourcePlayer = SourcePlayer;
			await PowerCmd.Apply(choiceContext, transferred, nextEnemy, base.Amount, SourcePlayer?.Creature, null);
		}
		if (nextEnemy.IsAlive)
		{
			IsaacAttackVfx.PulseOrbitingFetusAttack(nextEnemy);
			await CreatureCmd.Damage(choiceContext, nextEnemy, FetusDamage, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		IsaacAttackVfx.DetachOrbitingFetusVisual(oldOwner);
		return Task.CompletedTask;
	}
}
