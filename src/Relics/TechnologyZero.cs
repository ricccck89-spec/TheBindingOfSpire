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

public class TechnologyZero : RelicModel
{
	private bool _procActive;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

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
		List<Creature> others = base.Owner?.Creature?.CombatState?.HittableEnemies
			.Where((Creature e) => e.IsAlive && e != cardPlay.Target)
			.ToList() ?? new List<Creature>();
		if (others.Count == 0)
		{
			return;
		}
		Creature arc = others[base.Owner.RunState.Rng.CombatTargets.NextInt(others.Count)];
		_procActive = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayElectricArc(cardPlay.Target ?? base.Owner.Creature, arc, redVariant: true);
			await CreatureCmd.Damage(context, arc, base.DynamicVars.Damage.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}
		finally
		{
			_procActive = false;
		}
	}
}
