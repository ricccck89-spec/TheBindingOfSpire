using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using BindingOfTheSpire.Encounters;

namespace BindingOfTheSpire.Patches.AddBosses;

internal static class ActTwoBossInjectionHook
{
	private static IEnumerable<EncounterModel> AppendActTwoBosses(IEnumerable<EncounterModel> original)
	{
		foreach (EncounterModel entry in original)
		{
			yield return entry;
		}

		yield return ModelDb.Encounter<SirenBoss>();
		yield return ModelDb.Encounter<HereticBoss>();
	}

	private static IEnumerable<EncounterModel> AppendActTwoDiscoveryOrder(IEnumerable<EncounterModel> original)
	{
		List<EncounterModel> list = original.ToList();
		EncounterModel heretic = ModelDb.Encounter<HereticBoss>();
		EncounterModel siren = ModelDb.Encounter<SirenBoss>();
		if (!list.Contains(heretic))
		{
			list.Add(heretic);
		}
		if (!list.Contains(siren))
		{
			list.Add(siren);
		}
		return list;
	}

	[HarmonyPatch(typeof(Hive), "GenerateAllEncounters")]
	private static class HivePostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActTwoBosses(__result);
		}
	}

	[HarmonyPatch(typeof(Hive), nameof(Hive.BossDiscoveryOrder), MethodType.Getter)]
	private static class HiveDiscoveryOrderPostfix
	{
		private static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			__result = AppendActTwoDiscoveryOrder(__result);
		}
	}
}
