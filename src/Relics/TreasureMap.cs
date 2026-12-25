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
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class TreasureMap : RelicModel
{
	private int _nonCombatSteps;

	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override int DisplayAmount => _nonCombatSteps;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("StepsNeeded", 3m),
		new IntVar("BonusGold", 25m)
	};

	[SavedProperty]
	public int NonCombatSteps
	{
		get => _nonCombatSteps;
		set
		{
			AssertMutable();
			_nonCombatSteps = value;
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (base.Owner == null || room is CombatRoom)
		{
			return;
		}
		NonCombatSteps++;
		int needed = (int)base.DynamicVars["StepsNeeded"].BaseValue;
		if (NonCombatSteps >= needed)
		{
			NonCombatSteps = 0;
			Flash();
			if (base.Owner.RunState.Rng.TreasureRoomRelics.NextInt(2) == 0)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.58f);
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
