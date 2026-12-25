using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class DeathsTouch : RelicModel
{
	private bool _isReaping;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("DamageBonus", 3m),
		new IntVar("SplashPercent", 35m)
	};

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner?.Creature || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 0m;
		}
		return base.DynamicVars["DamageBonus"].BaseValue;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_isReaping
			|| !CombatManager.Instance.IsInProgress
			|| command?.Attacker != base.Owner?.Creature
			|| command.Results == null
			|| command.ModelSource is not CardModel card
			|| card.Type != CardType.Attack
			|| !command.IsSingleTargeted)
		{
			return;
		}

		ICombatState? combatState = base.Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		HashSet<Creature> hitTargets = new HashSet<Creature>();
		int totalHitDamage = 0;
		foreach (IEnumerable<DamageResult> hitResults in command.Results)
		{
			if (hitResults == null)
			{
				continue;
			}
			foreach (DamageResult result in hitResults)
			{
				if (result.Receiver != null && result.Receiver.IsEnemy && result.TotalDamage > 0)
				{
					hitTargets.Add(result.Receiver);
					totalHitDamage += result.TotalDamage;
				}
			}
		}

		if (totalHitDamage <= 0 || hitTargets.Count == 0)
		{
			return;
		}

		List<Creature> otherEnemies = combatState.HittableEnemies
			.Where((Creature e) => e.IsAlive && !hitTargets.Contains(e))
			.ToList();
		if (otherEnemies.Count == 0)
		{
			return;
		}

		int splashDamage = Math.Max(1, (int)Math.Floor(totalHitDamage * (base.DynamicVars["SplashPercent"].IntValue / 100.0)));
		_isReaping = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayDeathsTouchScytheSweep(base.Owner?.Creature, otherEnemies);
			await CreatureCmd.Damage(choiceContext, otherEnemies, new DamageVar(splashDamage, ValueProp.Unpowered | ValueProp.Unblockable), base.Owner.Creature);
		}
		finally
		{
			_isReaping = false;
		}
	}
}
