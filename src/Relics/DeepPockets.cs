using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class DeepPockets : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("InterestRate", 20m),
		new IntVar("MaxInterest", 60m)
	};

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (base.Owner == null)
		{
			return;
		}
		int gold = base.Owner.Gold;
		int interest = (gold / 100) * (int)base.DynamicVars["InterestRate"].BaseValue;
		interest = Math.Min(interest, (int)base.DynamicVars["MaxInterest"].BaseValue);
		if (interest > 0)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.60f);
			await PlayerCmd.GainGold(interest, base.Owner);
		}
	}
}
