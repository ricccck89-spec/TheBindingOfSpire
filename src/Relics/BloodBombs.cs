using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class BloodBombs : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("MaxHpGain", 8m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLOOD_FIRE, 0.60f);
		await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["MaxHpGain"].BaseValue);
		await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["MaxHpGain"].BaseValue);
	}
}
