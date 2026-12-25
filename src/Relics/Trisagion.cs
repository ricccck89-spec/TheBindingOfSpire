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

public class Trisagion : RelicModel
{
	private bool _procActive;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(5m, ValueProp.Unblockable | ValueProp.Unpowered)
	};

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_procActive || !CombatManager.Instance.IsInProgress || cardPlay?.Card?.Owner != base.Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		_procActive = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayTrisagionWave(base.Owner?.Creature, enemies);
			foreach (Creature enemy in enemies)
			{
				if (enemy.IsAlive)
				{
					await CreatureCmd.Damage(context, enemy, base.DynamicVars.Damage.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_procActive = false;
		}
	}
}
