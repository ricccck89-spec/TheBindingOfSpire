using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches;

public class GrabBagFilterHook
{
	[HarmonyPatch(typeof(RelicGrabBag), "Populate", new[] { typeof(Player), typeof(Rng) })]
	[HarmonyPatch(typeof(RelicGrabBag), "Populate", new[] { typeof(IEnumerable<RelicModel>), typeof(Rng) })]
	public static class PatchPopulate
	{
		public static void Prefix(RelicGrabBag __instance)
		{
			if (AccessTools.Field(typeof(RelicGrabBag), "_rarities").GetValue(null) is not HashSet<RelicRarity> rarities)
			{
				return;
			}

			rarities.Add(RelicRarity.Starter);
			rarities.Add(RelicRarity.Event);
		}
	}
}
