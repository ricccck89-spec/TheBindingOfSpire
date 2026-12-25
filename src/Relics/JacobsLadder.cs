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

public class JacobsLadder : RelicModel
{
	private bool _procActive;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(3m, ValueProp.Unblockable | ValueProp.Unpowered)
	};

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		if (_procActive || !CombatManager.Instance.IsInProgress || dealer != base.Owner?.Creature || cardSource == null || cardSource.Type != CardType.Attack || result.TotalDamage <= 0 || target == null || !target.IsEnemy)
		{
			return;
		}
		List<Creature> others = base.Owner?.Creature?.CombatState?.HittableEnemies
			.Where((Creature e) => e.IsAlive && e != target)
			.ToList() ?? new List<Creature>();
		if (others.Count == 0)
		{
			return;
		}
		_procActive = true;
		try
		{
			Flash();
			foreach (Creature other in others)
			{
				if (other.IsAlive)
				{
					IsaacAttackVfx.PlayElectricArc(target, other, redVariant: false);
					await CreatureCmd.Damage(choiceContext, other, base.DynamicVars.Damage.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_procActive = false;
		}
	}
}
