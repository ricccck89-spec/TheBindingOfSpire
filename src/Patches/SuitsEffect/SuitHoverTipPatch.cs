using System.Collections.Generic;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches.SuitsEffect;

/// <summary>
/// Automatically appends Transformation Set HoverTips (with live collection progress and full set bonus)
/// to every relic that belongs to any of the 12 Binding of Isaac transformation pools.
/// </summary>
internal static class SuitHoverTipPatch
{
	private static readonly Dictionary<string, Texture2D?> IconCache = new();

	private static Texture2D? LoadSuitIcon(string path)
	{
		if (IconCache.TryGetValue(path, out Texture2D? cached) && (cached == null || GodotObject.IsInstanceValid(cached)))
		{
			return cached;
		}

		Texture2D? loaded = ResourceLoader.Exists(path)
			? ResourceLoader.Load<Texture2D>(path, null, ResourceLoader.CacheMode.Reuse)
			: null;
		IconCache[path] = loaded;
		return loaded;
	}

	private static Player? ResolveContextPlayer(RelicModel relic)
	{
		if (!relic.IsCanonical && relic.Owner != null)
		{
			return relic.Owner;
		}

		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		return runState != null ? LocalContext.GetMe(runState) : null;
	}

	private static IEnumerable<IHoverTip> AppendSuitTips(RelicModel relic, IEnumerable<IHoverTip>? existing)
	{
		if (existing != null)
		{
			foreach (IHoverTip tip in existing)
			{
				yield return tip;
			}
		}

		IReadOnlyList<TransformationSet> suits = SuitRegistry.GetSuitsForPiece(relic.Id);
		if (suits.Count == 0)
		{
			yield break;
		}

		Player? contextPlayer = ResolveContextPlayer(relic);

		foreach (TransformationSet suit in suits)
		{
			LocString suitName = new LocString("relics", $"{suit.LocKeyPrefix}.name");
			LocString suitDesc = new LocString("relics", $"{suit.LocKeyPrefix}.description");

			LocString titleLoc;
			if (contextPlayer != null && TransformationTracker.TryGetSuitState(contextPlayer, suit.SuitId, out int collected, out int threshold, out bool activated))
			{
				if (activated)
				{
					titleLoc = new LocString("relics", "SUIT_HOVER.titleActive");
					titleLoc.Add("SuitName", suitName);
				}
				else
				{
					titleLoc = new LocString("relics", "SUIT_HOVER.titleProgress");
					titleLoc.Add("SuitName", suitName);
					titleLoc.Add("Collected", collected);
					titleLoc.Add("Threshold", threshold);
				}
			}
			else
			{
				titleLoc = new LocString("relics", "SUIT_HOVER.titleLibrary");
				titleLoc.Add("SuitName", suitName);
				titleLoc.Add("Threshold", suit.Threshold);
			}

			yield return new HoverTip(titleLoc, suitDesc, LoadSuitIcon(suit.IconPath));
		}
	}

	[HarmonyPatch(typeof(RelicModel), "HoverTips", MethodType.Getter)]
	private static class RelicHoverTipsPatch
	{
		private static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
		{
			if (SuitRegistry.GetSuitsForPiece(__instance.Id).Count > 0)
			{
				__result = AppendSuitTips(__instance, __result);
			}
		}
	}

	[HarmonyPatch(typeof(RelicModel), "HoverTipsExcludingRelic", MethodType.Getter)]
	private static class RelicHoverTipsExcludingPatch
	{
		private static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
		{
			if (SuitRegistry.GetSuitsForPiece(__instance.Id).Count > 0)
			{
				__result = AppendSuitTips(__instance, __result);
			}
		}
	}
}
