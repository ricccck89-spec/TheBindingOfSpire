using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Godhead : RelicModel
{
	private bool _procActive;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("AuraPct", 30m),
		new IntVar("MinDamage", 3m)
	};

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (_procActive
			|| !CombatManager.Instance.IsInProgress
			|| dealer != base.Owner?.Creature
			|| cardSource == null
			|| cardSource.Type != CardType.Attack
			|| result.TotalDamage <= 0
			|| target == null
			|| !target.IsEnemy)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		int pct = base.DynamicVars["AuraPct"].IntValue;
		int minDmg = base.DynamicVars["MinDamage"].IntValue;
		decimal auraDmg = Math.Max(minDmg, Math.Floor(result.TotalDamage * (pct / 100m)));

		_procActive = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayGodheadHomingHaloShot(base.Owner.Creature, target, enemies);
			foreach (Creature enemy in enemies)
			{
				if (enemy.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, enemy, auraDmg, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_procActive = false;
		}
	}
}
