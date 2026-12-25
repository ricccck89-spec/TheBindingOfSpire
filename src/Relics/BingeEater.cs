using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class BingeEater : RelicModel
{
	private static bool IsFoodRelic(RelicModel relic)
	{
		return relic is Dinner or Lunch or Dessert or Breakfast or RottenMeat or Snack or Meat or RawLiver or RedStew;
	}

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("InitialMaxHp", 10m),
		new IntVar("PerRelicMaxHp", 3m),
		new IntVar("PerRelicHeal", 5m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.72f);
		await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["InitialMaxHp"].BaseValue);
		await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["InitialMaxHp"].BaseValue);
	}

	internal async Task OnFoodRelicObtainedAsync(RelicModel relic)
	{
		if (relic != null && relic != this && IsFoodRelic(relic))
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.68f);
			await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["PerRelicMaxHp"].BaseValue);
			await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["PerRelicHeal"].BaseValue);
		}
	}

	public override async Task AfterCombatVictory(MegaCrit.Sts2.Core.Rooms.CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (room.RoomType == MegaCrit.Sts2.Core.Rooms.RoomType.Elite || room.RoomType == MegaCrit.Sts2.Core.Rooms.RoomType.Boss)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.56f);
			await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["PerRelicMaxHp"].BaseValue);
			await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["PerRelicHeal"].BaseValue);
		}
	}
}
