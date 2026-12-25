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

public class OldBandage : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("MaxHpGain", 4m),
		new IntVar("Chance", 35m),
		new IntVar("HealAmount", 4m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BAND_AID_PICKUP, 0.56f);
		await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["MaxHpGain"].BaseValue);
		await CreatureCmd.Heal(base.Owner.Creature, 8m);
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (target != base.Owner?.Creature || result.UnblockedDamage <= 0 || !target.IsAlive)
		{
			return;
		}
		int chance = (int)base.DynamicVars["Chance"].BaseValue;
		if (base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(100) < chance)
		{
			Flash();
			RelicPresentationHelper.PlayPckSfx(AudioClipIds.VAMP, 0.55f);
			await CreatureCmd.Heal(target, base.DynamicVars["HealAmount"].BaseValue);
		}
	}
}
