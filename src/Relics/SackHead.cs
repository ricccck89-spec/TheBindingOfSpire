using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class SackHead : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (room.RoomType == RoomType.Treasure)
		{
			await GrantRandomConsumable();
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (room.RoomType == RoomType.Elite)
		{
			await GrantRandomConsumable();
		}
	}

	private async Task GrantRandomConsumable()
	{
		List<ConsumableDefinition> pool = ConsumableRegistry.All
			.Where((ConsumableDefinition d) => d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Pill)
			.ToList();
		if (pool.Count == 0)
		{
			return;
		}
		ConsumableDefinition picked = pool[base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(pool.Count)];
		if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
		{
			Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.52f);
			await ConsumableManager.TryGrantConsumableAsync(base.Owner, mut);
		}
	}
}
