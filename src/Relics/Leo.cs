using System.Collections.Generic;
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

public class Leo : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unpowered | ValueProp.Unblockable)
	};

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner?.Creature || target == null || !target.IsEnemy || props.HasFlag(ValueProp.Unpowered))
		{
			return 1m;
		}
		return target.Block > 0 ? 1.5m : 1m;
	}

	public override async Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature? breaker)
	{
		if (!CombatManager.Instance.IsInProgress || breaker != base.Owner?.Creature || target == null || !target.IsEnemy || !target.IsAlive)
		{
			return;
		}
		Flash(new Creature[] { target });
		RelicPresentationHelper.PlayPckSfxVariant(RelicPresentationHelper.RockCrumbleKeys, 0.55f);
		await CreatureCmd.Damage(choiceContext, target, base.DynamicVars.Damage, base.Owner.Creature);
	}
}
