using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Blitz;
using MegaCrit.Sts2.Core.Models.Events;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Patches;

public class AncientEventHook
{
	private static readonly Type[] AncientRelicTypes = [typeof(RKey), typeof(DeathCertificate)];

	private static EventOption? CreateAncientRelicOption(AncientEventModel ancient, Type relicType)
	{
		MethodInfo? relicOptionMethod = AccessTools.Method(
			typeof(AncientEventModel),
			"RelicOption",
			[typeof(string)],
			[relicType]);

		return relicOptionMethod?.Invoke(ancient, ["INITIAL"]) as EventOption;
	}

	[HarmonyPatch(typeof(Darv), "GenerateInitialOptions")]
	public static class PatchGenerateInitialOptions
	{
		public static void Postfix(Darv __instance, ref IReadOnlyList<EventOption> __result)
		{
			List<EventOption> options = __result.ToList();
			if (options.Count <= 1)
			{
				return;
			}

			List<Type> candidates = [];
			if (__instance.Owner.Relics.All(relic => relic is not RKey))
			{
				candidates.Add(typeof(RKey));
			}

			if (__instance.Owner.Relics.All(relic => relic is not DeathCertificate))
			{
				candidates.Add(typeof(DeathCertificate));
			}

			if (candidates.Count == 0 || !__instance.Rng.NextBool())
			{
				return;
			}

			Type chosenRelicType = candidates[__instance.Rng.NextInt(0, candidates.Count)];
			EventOption? replacement = CreateAncientRelicOption(__instance, chosenRelicType);
			if (replacement != null)
			{
				options[1] = replacement;
				__result = options;
			}
		}
	}

	[HarmonyPatch(typeof(Darv), "get_AllPossibleOptions")]
	public static class PatchGetAllPossibleOptions
	{
		public static void Postfix(Darv __instance, ref IEnumerable<EventOption> __result)
		{
			if (__result == null)
			{
				Log.Warn("AncientEventHook.PatchGetAllPossibleOptions result is null!");
				return;
			}

			List<EventOption> options = __result.ToList();
			foreach (Type ancientRelicType in AncientRelicTypes)
			{
				EventOption? ancientOption = CreateAncientRelicOption(__instance, ancientRelicType);
				if (ancientOption != null)
				{
					options.Add(ancientOption);
				}
			}

			__result = options;
		}
	}

	[HarmonyPatch(typeof(Neow), "GenerateInitialOptions")]
	public static class PatchNeowGenerateInitialOptions
	{
		public static void Postfix(Neow __instance, ref IReadOnlyList<EventOption> __result)
		{
			if (__instance.Owner == null
				|| __instance.Owner.RunState.RunModels.OfType<BlitzRunModel>().Any()
				|| __instance.Owner.RunState.Modifiers.Count > 0)
			{
				return;
			}

			List<EventOption> options = __result.ToList();
			if (options.Any(option => option.Relic is KeepersGift))
			{
				return;
			}

			EventOption? giftOption = CreateAncientRelicOption(__instance, typeof(KeepersGift));
			if (giftOption != null)
			{
				options.Add(giftOption);
				__result = options;
			}
		}
	}

	[HarmonyPatch(typeof(Neow), "get_AllPossibleOptions")]
	public static class PatchNeowGetAllPossibleOptions
	{
		public static void Postfix(Neow __instance, ref IEnumerable<EventOption> __result)
		{
			if (__result == null)
			{
				Log.Warn("AncientEventHook.PatchNeowGetAllPossibleOptions result is null!");
				return;
			}

			List<EventOption> options = __result.ToList();
			if (options.Any(option => option.Relic is KeepersGift))
			{
				return;
			}

			EventOption? giftOption = CreateAncientRelicOption(__instance, typeof(KeepersGift));
			if (giftOption != null)
			{
				options.Add(giftOption);
				__result = options;
			}
		}
	}
}
