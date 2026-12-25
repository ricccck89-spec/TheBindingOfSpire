using System;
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

public class PiggyBank : RelicModel
{
	private int _goldEarnedThisCombat;

	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("GoldPerHit", 10m),
		new IntVar("CombatCap", 40m)
	};

	public override Task BeforeCombatStart()
	{
		_goldEarnedThisCombat = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PENNY_PICKUP, 0.62f);
		await PlayerCmd.GainGold(20m, base.Owner);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != base.Owner?.Creature || result.UnblockedDamage <= 0 || !target.IsAlive)
		{
			return;
		}
		int cap = (int)base.DynamicVars["CombatCap"].BaseValue;
		if (_goldEarnedThisCombat >= cap)
		{
			return;
		}
		int gain = Math.Min((int)base.DynamicVars["GoldPerHit"].BaseValue, cap - _goldEarnedThisCombat);
		_goldEarnedThisCombat += gain;
		Flash();
		IsaacAttackVfx.PlayCoinShower(target, 3);
		await PlayerCmd.GainGold(gain, base.Owner);
	}
}
