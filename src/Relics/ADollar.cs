using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class ADollar : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new GoldVar(1300) };

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.68f);
		await PlayerCmd.GainGold(base.DynamicVars.Gold.BaseValue, base.Owner);
	}
}
