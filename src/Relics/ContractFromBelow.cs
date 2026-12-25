using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class ContractFromBelow : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusGold", 35m),
		new IntVar("SelfDamage", 2m)
	};

	public override async Task BeforeCombatStart()
	{
		if (base.Owner?.Creature == null || !base.Owner.Creature.IsAlive)
		{
			return;
		}
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.48f);
		// Prevent killing the player during BeforeCombatStart (which soft-locks combat without drawing cards)
		int hpLoss = System.Math.Min((int)base.DynamicVars["SelfDamage"].BaseValue, System.Math.Max(0, base.Owner.Creature.CurrentHp - 1));
		if (hpLoss > 0)
		{
			await CreatureCmd.Damage(new BlockingPlayerChoiceContext(), base.Owner.Creature, hpLoss, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		Flash();
		await PlayerCmd.GainGold(base.DynamicVars["BonusGold"].BaseValue, base.Owner);
	}
}
