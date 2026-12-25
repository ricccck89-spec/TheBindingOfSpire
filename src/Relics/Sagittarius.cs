using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Sagittarius : RelicModel
{
	private bool _isPiercing;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Percent", 50m)
	};

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_isPiercing || !CombatManager.Instance.IsInProgress || command?.Attacker != base.Owner?.Creature || command.Results == null)
		{
			return;
		}

		ICombatState? combatState = base.Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		// 汇总本次攻击命中的主要目标与总伤害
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

		List<Creature> otherEnemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive && !hitTargets.Contains(e)).ToList();
		if (otherEnemies.Count == 0)
		{
			return;
		}

		int pierceDamage = Math.Max(1, (int)Math.Floor(totalHitDamage * (base.DynamicVars["Percent"].IntValue / 100.0)));
		Creature secondaryTarget = otherEnemies[base.Owner.RunState.Rng.CombatTargets.NextInt(otherEnemies.Count)];

		_isPiercing = true;
		try
		{
			Flash(new Creature[] { secondaryTarget });
			await CreatureCmd.Damage(choiceContext, secondaryTarget, new DamageVar(pierceDamage, ValueProp.Unpowered | ValueProp.Unblockable), base.Owner.Creature);
		}
		finally
		{
			_isPiercing = false;
		}
	}
}
