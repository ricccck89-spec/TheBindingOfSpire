using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using BindingOfTheSpire.Encounters;

namespace BindingOfTheSpire.Patches.AddBosses;

internal static class ActOneEliteInjectionHook
{
	private static IEnumerable<EncounterModel> AppendActOneElites(IEnumerable<EncounterModel> original)
	{
		foreach (EncounterModel entry in original)
		{
			yield return entry;
		}

		yield return ModelDb.Encounter<MonstroElite>();
		yield return ModelDb.Encounter<DukeOfFliesElite>();
		yield return ModelDb.Encounter<GeminiElite>();
	}

	[HarmonyPatch(typeof(Overgrowth), "GenerateAllEncounters")]
	private static class OvergrowthElitePostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneElites(__result);
		}
	}

	[HarmonyPatch(typeof(Underdocks), "GenerateAllEncounters")]
	private static class UnderdocksElitePostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActOneElites(__result);
		}
	}
}
