using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class TrinityShield : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new BlockVar(12m, ValueProp.Unpowered),
		new IntVar("BlockBonus", 3m)
	};

	public override async Task BeforeCombatStart()
	{
		Flash(); IsaacAttackVfx.PlayShieldBlockSpark(base.Owner?.Creature);
		await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block, null);
	}

	public override decimal ModifyBlockAdditive(MegaCrit.Sts2.Core.Entities.Creatures.Creature target, decimal block, ValueProp props, CardModel? cardSource, MegaCrit.Sts2.Core.Entities.Cards.CardPlay? cardPlay)
	{
		if (target == base.Owner?.Creature && cardSource != null)
		{
			return base.DynamicVars["BlockBonus"].BaseValue;
		}
		return 0m;
	}
}
