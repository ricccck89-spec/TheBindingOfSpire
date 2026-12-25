using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Events;

public class IsaacAngelRoom : EventModel
{
	private SanctumOfferBoard? _inventory;

	public SanctumOfferBoard Inventory
	{
		get => _inventory!;
		private set
		{
			AssertMutable();
			_inventory = value;
		}
	}

	public static IsaacAngelRoom? Instance { get; private set; }

	public override EventLayoutType LayoutType => EventLayoutType.Custom;

	public override IEnumerable<string> GetAssetPaths(IRunState runState) => [];

	public override IEnumerable<LocString> GameInfoOptions => [];

	protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [];

	protected override Task BeforeEventStarted(bool isPreFinished)
	{
		Inventory = new SanctumOfferBoard(Owner);
		int slotCount = DevilAngelPoolHelper.RollAngelSlotCount(Rng);
		PersistentRunState modSave = IsaacPlugin.modSave;

		if (modSave.AngelRelicPool == null || modSave.AngelRelicPool.Count == 0)
		{
			modSave.AngelRelicPool = IsaacPlugin.BuildAngelPoolSnapshot();
		}

		List<ModelId> candidates = modSave.AngelRelicPool
			.Where(modelId => !Owner.Relics.Any(relic => relic.Id.Equals(modelId)))
			.Distinct()
			.ToList();

		if (candidates.Count < slotCount)
		{
			foreach (ModelId fallbackId in IsaacPlugin.BuildAngelPoolSnapshot())
			{
				if (!candidates.Contains(fallbackId) && !Owner.Relics.Any(relic => relic.Id.Equals(fallbackId)))
				{
					candidates.Add(fallbackId);
				}
			}
		}

		while (candidates.Count < slotCount)
		{
			candidates.Add(ModelDb.GetId<Circlet>());
		}

		List<ModelId> selectedRelicIds = DevilAngelPoolHelper.PickWeightedRelics(candidates, slotCount, Rng, maxQ4PerRoom: 1);
		foreach (ModelId relicId in selectedRelicIds)
		{
			if (LocalContext.IsMe(Owner) && modSave.AngelRelicPool.Contains(relicId))
			{
				modSave.AngelRelicPool.Remove(relicId);
			}

			RelicModel relic = ModelDb.GetById<RelicModel>(relicId);
			Inventory.AddDevilRelicEntry(new AngelRelicEntry(relic.ToMutable(), Owner));
		}

		Instance = this;
		return Task.CompletedTask;
	}
}
