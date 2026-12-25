using System;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Infamy : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		if (timing == DamagePreviewTiming.None
			&& target == base.Owner?.Creature
			&& amount > 1m
			&& (props & ValueProp.Unblockable) == 0
			&& base.Owner.RunState.Rng.CombatTargets.NextInt(100) < 35)
		{
			Flash(); IsaacAttackVfx.PlayShieldBlockSpark(base.Owner?.Creature);
			IsaacAttackVfx.PlayHolyMantleBreak(base.Owner.Creature);
			return Math.Max(1m, Math.Floor(amount * 0.5m));
		}
		return amount;
	}
}
