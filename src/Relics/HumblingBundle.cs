using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class HumblingBundle : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusGold", 25m),
		new IntVar("ConsumableChance", 40m)
	};

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (base.Owner == null)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.58f);
		await PlayerCmd.GainGold(base.DynamicVars["BonusGold"].BaseValue, base.Owner);

		if (base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(100) < (int)base.DynamicVars["ConsumableChance"].BaseValue)
		{
			List<ConsumableDefinition> pool = ConsumableRegistry.All
				.Where(d => d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Pill)
				.ToList();
			if (pool.Count > 0)
			{
				ConsumableDefinition picked = pool[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(pool.Count)];
				if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
				{
					await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
				}
			}
		}
	}
}
