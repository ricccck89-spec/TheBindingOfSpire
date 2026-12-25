using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class GreedsGullet : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulPer50Gold", 3m),
		new IntVar("MaxSoulCap", 15m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_TURN, 0.60f);
		await PlayerCmd.GainGold(40m, base.Owner);
	}

	public override async Task BeforeCombatStart()
	{
		if (base.Owner == null)
		{
			return;
		}
		int targetCap = Math.Min(
			(int)base.DynamicVars["MaxSoulCap"].BaseValue,
			(base.Owner.Gold / 50) * (int)base.DynamicVars["SoulPer50Gold"].BaseValue);
		if (targetCap <= 0)
		{
			return;
		}
		IsaacPlugin.modSave.SoulHeart.TryGetValue(base.Owner.NetId, out int currentSoul);
		int gain = targetCap - currentSoul;
		if (gain > 0)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_TURN, 0.55f);
			await SoulShieldCommand.GainSoulHeart(base.Owner, gain);
		}
	}
}
