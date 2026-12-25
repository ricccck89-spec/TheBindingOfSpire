using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class BlueMap : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Chance", 50m),
		new IntVar("BonusSoul", 6m),
		new IntVar("BonusGold", 20m)
	};

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (base.Owner == null || room is not EventRoom)
		{
			return;
		}
		if (base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(100) < (int)base.DynamicVars["Chance"].BaseValue)
		{
			Flash();
			if (base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(2) == 0)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.58f);
				await SoulShieldCommand.GainSoulHeart(base.Owner, (int)base.DynamicVars["BonusSoul"].BaseValue);
				await PlayerCmd.GainGold(base.DynamicVars["BonusGold"].BaseValue, base.Owner);
			}
			else
			{
				List<ConsumableDefinition> pool = ConsumableRegistry.All
					.Where(d => d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Pill)
					.ToList();
				if (pool.Count > 0)
				{
					ConsumableDefinition picked = pool[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(pool.Count)];
					if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
					{
						RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.55f);
						await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
					}
				}
			}
		}
	}
}
