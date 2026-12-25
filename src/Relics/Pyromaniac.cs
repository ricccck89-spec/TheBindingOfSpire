using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Pyromaniac : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("MaxHpGain", 10m),
		new IntVar("BlockOnHit", 4m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.52f);
		await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["MaxHpGain"].BaseValue);
		await CreatureCmd.Heal(base.Owner.Creature, base.Owner.Creature.MaxHp);
		BombCmd.AddBombs(base.Owner, 3);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target == base.Owner?.Creature && result.UnblockedDamage > 0 && target.IsAlive)
		{
			Flash();
			await CreatureCmd.GainBlock(target, base.DynamicVars["BlockOnHit"].BaseValue, ValueProp.Unpowered, null);
		}
	}
}
