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

public class IsaacDevilRoom : EventModel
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

	public static IsaacDevilRoom? Instance { get; private set; }

	public override EventLayoutType LayoutType => EventLayoutType.Custom;

	public override IEnumerable<string> GetAssetPaths(IRunState runState) => [];

	public override IEnumerable<LocString> GameInfoOptions => [];

	protected override IReadOnlyList<EventOption> GenerateInitialOptions() => [];

	protected override Task BeforeEventStarted(bool isPreFinished)
	{
		Inventory = new SanctumOfferBoard(Owner);
		PersistentRunState modSave = IsaacPlugin.modSave;

		if (modSave.DevilRelicPool == null || modSave.DevilRelicPool.Count == 0)
		{
			modSave.DevilRelicPool = IsaacPlugin.BuildDevilPoolSnapshot();
		}

		List<ModelId> candidates = modSave.DevilRelicPool
			.Where(modelId => !Owner.Relics.Any(relic => relic.Id.Equals(modelId)))
			.Distinct()
			.ToList();

		int slotCount = DevilAngelPoolHelper.RollDevilSlotCount(Rng);
		if (candidates.Count < slotCount)
		{
			foreach (ModelId fallbackId in IsaacPlugin.BuildDevilPoolSnapshot())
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

		List<ModelId> pickedRelicIds = DevilAngelPoolHelper.PickWeightedRelics(candidates, slotCount, Rng, maxQ4PerRoom: 1);
		List<RelicModel> selectedRelics = [];
		foreach (ModelId relicId in pickedRelicIds)
		{
			if (LocalContext.IsMe(Owner) && modSave.DevilRelicPool.Contains(relicId))
			{
				modSave.DevilRelicPool.Remove(relicId);
			}

			selectedRelics.Add(ModelDb.GetById<RelicModel>(relicId));
		}

		foreach (RelicModel relic in selectedRelics)
		{
			Inventory.AddDevilRelicEntry(new PactRelicOffer(relic.ToMutable(), Owner));
		}

		Instance = this;
		return Task.CompletedTask;
	}
}
