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

public class Haemolacria : RelicModel
{
	private bool _procActive;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Drops", 3m),
		new DamageVar(3m, ValueProp.Unpowered)
	};

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_procActive || !CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		ICombatState? cs = base.Owner?.Creature?.CombatState;
		if (cs == null || !cs.HittableEnemies.Any((Creature e) => e.IsAlive))
		{
			return;
		}
		_procActive = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayHaemolacriaBurst(cardPlay.Target ?? base.Owner.Creature);
			int drops = base.DynamicVars["Drops"].IntValue;
			for (int i = 0; i < drops; i++)
			{
				List<Creature> alive = cs.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
				if (alive.Count == 0)
				{
					break;
				}
				Creature target = alive[base.Owner.RunState.Rng.CombatTargets.NextInt(alive.Count)];
				await CreatureCmd.Damage(context, target, base.DynamicVars.Damage.BaseValue, ValueProp.Unpowered, null);
			}
		}
		finally
		{
			_procActive = false;
		}
	}
}
