using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Encounters;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;

namespace BindingOfTheSpire.Patches.AddBosses;

public class GloryPatch
{
	[HarmonyPatch(typeof(Glory), "GenerateAllEncounters")]
	public static class PatchGenerateAllEncountersGlory
	{
		public static void Postfix(Glory __instance, ref IEnumerable<EncounterModel> __result)
		{
			List<EncounterModel> list = __result.ToList();
			list.Add(ModelDb.Encounter<DogmaBoss>());
			__result = list;
		}
	}

	[HarmonyPatch(typeof(Glory), nameof(Glory.BossDiscoveryOrder), MethodType.Getter)]
	public static class PatchBossDiscoveryOrderGlory
	{
		public static void Postfix(ref IEnumerable<EncounterModel> __result)
		{
			List<EncounterModel> list = __result.ToList();
			EncounterModel dogma = ModelDb.Encounter<DogmaBoss>();
			if (!list.Contains(dogma))
			{
				list.Add(dogma);
			}
			__result = list;
		}
	}
}
