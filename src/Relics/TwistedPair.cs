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

public class TwistedPair : RelicModel
{
	private bool _isFollowingUp;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Hits", 2m),
		new DamageVar(4m, ValueProp.Unpowered)
	};

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_isFollowingUp
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay?.Card?.Owner != base.Owner
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}

		int hits = base.DynamicVars["Hits"].IntValue;
		_isFollowingUp = true;
		try
		{
			bool flashed = false;
			for (int i = 0; i < hits; i++)
			{
				Creature? target = ResolveTarget(cardPlay.Target, combatState);
				if (target == null)
				{
					break;
				}
				if (!flashed)
				{
					Flash(new Creature[] { target });
					IsaacAttackVfx.PlayTwistedPairTwinShots(base.Owner?.Creature, target);
					flashed = true;
				}
				await CreatureCmd.Damage(context, target, base.DynamicVars.Damage, base.Owner.Creature);
			}
		}
		finally
		{
			_isFollowingUp = false;
		}
	}

	private Creature? ResolveTarget(Creature? preferred, ICombatState combatState)
	{
		if (preferred != null && preferred.IsEnemy && preferred.IsAlive && preferred.IsHittable)
		{
			return preferred;
		}
		List<Creature> alive = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (alive.Count == 0)
		{
			return null;
		}
		return alive[base.Owner.RunState.Rng.CombatTargets.NextInt(alive.Count)];
	}
}
