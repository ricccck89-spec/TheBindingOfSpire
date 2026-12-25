using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Relics;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Events;

public class IsaacPlanetarium : EventModel
{
	[HarmonyPatch(typeof(Overgrowth), "get_AllEvents")]
	public static class PatchAddToPool1
	{
		public static void Postfix(Overgrowth __instance, ref IEnumerable<EventModel> __result)
		{
			AppendPlanetariumEvent(ref __result);
		}
	}

	[HarmonyPatch(typeof(Underdocks), "get_AllEvents")]
	public static class PatchAddToPool2
	{
		public static void Postfix(Underdocks __instance, ref IEnumerable<EventModel> __result)
		{
			AppendPlanetariumEvent(ref __result);
		}
	}

	[HarmonyPatch(typeof(Hive), "get_AllEvents")]
	public static class PatchAddToPool3
	{
		public static void Postfix(Hive __instance, ref IEnumerable<EventModel> __result)
		{
			AppendPlanetariumEvent(ref __result);
		}
	}

	[HarmonyPatch(typeof(Glory), "get_AllEvents")]
	public static class PatchAddToPool4
	{
		public static void Postfix(Glory __instance, ref IEnumerable<EventModel> __result)
		{
			AppendPlanetariumEvent(ref __result);
		}
	}

	private List<ModelId> _pool = [];

	protected override IEnumerable<DynamicVar> CanonicalVars => [new StringVar("RelicSlot0")];

	private static void AppendPlanetariumEvent(ref IEnumerable<EventModel> events)
	{
		List<EventModel> eventList = events.ToList();
		eventList.Add(ModelDb.Event<IsaacPlanetarium>());
		events = eventList;
	}

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		return
		[
			new EventOption(
				this,
				ChooseFirstRelic,
				"ISAAC_PLANETARIUM.pages.INITIAL.options.CHOOSE_0",
				HoverTipFactory.FromRelic(ModelDb.GetById<RelicModel>(_pool[0]))
			),
			new EventOption(
				this,
				LeaveRoom,
				"ISAAC_PLANETARIUM.pages.INITIAL.options.LEAVE"
			)
		];
	}

	public override void CalculateVars()
	{
		((StringVar)DynamicVars["RelicSlot0"]).StringValue = ModelDb.GetById<RelicModel>(_pool[0]).Title.GetFormattedText();
	}

	private async Task ChooseFirstRelic()
	{
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.72f);
		await RelicCmd.Obtain(ModelDb.GetById<RelicModel>(_pool[0]).ToMutable(), Owner);
		SetEventFinished(new LocString("events", "ISAAC_PLANETARIUM.pages.AFTER_CHOOSE.description"));
	}

	private Task LeaveRoom()
	{
		SetEventFinished(L10NLookup("ISAAC_PLANETARIUM.pages.LEAVE.description"));
		return Task.CompletedTask;
	}

	public static List<ModelId> GetAllPlanetariumRelics() =>
	[
		ModelDb.GetId<Sol>(),
		ModelDb.GetId<Mercurius>(),
		ModelDb.GetId<Venus>(),
		ModelDb.GetId<Terra>(),
		ModelDb.GetId<Luna>(),
		ModelDb.GetId<Neptunus>(),
		ModelDb.GetId<Uranus>(),
		ModelDb.GetId<Pluto>(),
		ModelDb.GetId<Mars>(),
		ModelDb.GetId<Jupiter>(),
		ModelDb.GetId<Saturnus>()
	];

	protected override Task BeforeEventStarted(bool isPreFinished)
	{
		HashSet<ModelId> ownedRelicIds = new(Owner.Relics.Select(relic => relic.Id));
		List<ModelId> candidates = GetAllPlanetariumRelics()
			.Where(relicId => !ownedRelicIds.Contains(relicId))
			.ToList();

		if (candidates.Count == 0)
		{
			candidates.Add(ModelDb.GetId<Circlet>());
		}

		_pool = candidates.UnstableShuffle(Owner.RunState.Rng.Niche);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.56f);
		return Task.CompletedTask;
	}
}
