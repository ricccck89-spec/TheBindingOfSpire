using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Phd : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("HealAmount", 10m),
		new IntVar("ConvertHeal", 8m)
	};

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.PILL_THUMBS_UP, 0.64f);
		await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["HealAmount"].BaseValue);
		await PlayerCmd.GainMaxPotionCount(1, base.Owner);
	}
}
