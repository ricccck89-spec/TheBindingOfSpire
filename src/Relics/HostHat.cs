using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class HostHat : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new BlockVar(8m, ValueProp.Unpowered),
		new DamageVar(5m, ValueProp.Unpowered)
	};

	public override async Task BeforeCombatStart()
	{
		if (base.Owner?.Creature == null) return;
		Flash();
		await CreatureCmd.GainBlock(base.Owner.Creature, base.DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == base.Owner?.Creature && result.UnblockedDamage > 0 && dealer != null && dealer.IsEnemy && dealer.IsAlive)
		{
			Flash();
			await CreatureCmd.GainBlock(target, 3m, ValueProp.Unpowered, null);
			await CreatureCmd.Damage(choiceContext, dealer, base.DynamicVars.Damage.BaseValue, ValueProp.Unpowered, null);
		}
	}
}
