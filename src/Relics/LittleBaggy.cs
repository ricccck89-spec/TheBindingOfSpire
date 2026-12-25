using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class LittleBaggy : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.PILL_THUMBS_UP, 0.58f);
		await PlayerCmd.GainMaxPotionCount(1, base.Owner);
		List<ConsumableDefinition> pills = ConsumableRegistry.All
			.Where((ConsumableDefinition d) => d.Category == ConsumableCategory.Pill)
			.ToList();
		for (int i = 0; i < 2 && pills.Count > 0; i++)
		{
			ConsumableDefinition picked = pills[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(pills.Count)];
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
			{
				await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
			}
		}
	}
}
