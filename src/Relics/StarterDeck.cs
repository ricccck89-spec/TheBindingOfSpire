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

public class StarterDeck : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.TAROT_CARD_USE, 0.64f);
		await PlayerCmd.GainMaxPotionCount(1, base.Owner);
		List<ConsumableDefinition> tarots = ConsumableRegistry.All
			.Where((ConsumableDefinition d) => d.Category == ConsumableCategory.Tarot)
			.ToList();
		for (int i = 0; i < 2 && tarots.Count > 0; i++)
		{
			ConsumableDefinition picked = tarots[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(tarots.Count)];
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
			{
				await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
			}
		}
	}
}
