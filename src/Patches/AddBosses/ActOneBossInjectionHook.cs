using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using BindingOfTheSpire.Encounters;

namespace BindingOfTheSpire.Patches.AddBosses;

internal static class ActOneBossInjectionHook
{
	private static IEnumerable<EncounterModel> AppendActOneBosses(IEnumerable<EncounterModel> original)
	{
		foreach (EncounterModel entry in original)
		{
			yield return entry;
		}

		EncounterModel plum = ModelDb.Encounter<BabyPlumBoss>();
		EncounterModel bumbino = ModelDb.Encounter<BumbinoBoss>();
		yield return plum;
		yield return plum;
		yield return bumbino;
		yield return bumbino;
	}

	private static IEnumerable<EncounterModel> AppendActOneDiscoveryOrder(IEnumerable<EncounterModel> original)
	{
		List<EncounterModel> list = original.ToList();
		EncounterModel bumbino = ModelDb.Encounter<BumbinoBoss>();
		EncounterModel plum = ModelDb.Encounter<BabyPlumBoss>();
		if (!list.Contains(bumbino))
		{
			list.Add(bumbino);
		}
		if (!list.Contains(plum))
		{
			list.Add(plum);
		}
		return list;
	}

	[HarmonyPatch(typeof(Overgrowth), "GenerateAllEncounters")]
	private static class OvergrowthPostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneBosses(__result);
		}
	}

	[HarmonyPatch(typeof(Underdocks), "GenerateAllEncounters")]
	private static class UnderdocksPostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneBosses(__result);
		}
	}

	[HarmonyPatch(typeof(Overgrowth), nameof(Overgrowth.BossDiscoveryOrder), MethodType.Getter)]
	private static class OvergrowthDiscoveryOrderPostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneDiscoveryOrder(__result);
		}
	}

	[HarmonyPatch(typeof(Underdocks), nameof(Underdocks.BossDiscoveryOrder), MethodType.Getter)]
	private static class UnderdocksDiscoveryOrderPostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneDiscoveryOrder(__result);
		}
	}
}
