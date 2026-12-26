using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Patches;

internal static class BatteryChargePreviewHook
{
	private const string ChargeIconPath = "res://images/relics/the_battery.png";

	private static readonly AccessTools.FieldRef<DynamicVar, AbstractModel?> OwnerField =
		AccessTools.FieldRefAccess<DynamicVar, AbstractModel?>("_owner");
	private static readonly AccessTools.FieldRef<DynamicVar, decimal> PreviewField =
		AccessTools.FieldRefAccess<DynamicVar, decimal>("_previewValue");

	private static Texture2D? _cachedChargeIcon;

	private static bool ShouldShowChargeRuleTip(RelicModel relic) =>
		relic is IChargeableRelic and not Eraser;

	private static IHoverTip CreateChargeRuleHoverTip()
	{
		if (_cachedChargeIcon == null || !GodotObject.IsInstanceValid(_cachedChargeIcon))
		{
			_cachedChargeIcon = ResourceLoader.Exists(ChargeIconPath)
				? ResourceLoader.Load<Texture2D>(ChargeIconPath, null, ResourceLoader.CacheMode.Reuse)
				: null;
		}

		LocString titleLoc = new LocString("relics", "ISAAC_CHARGE_RULE.hoverTipTitle");
		LocString descLoc = new LocString("relics", "ISAAC_CHARGE_RULE.hoverTipDescription");
		return new HoverTip(titleLoc, descLoc, _cachedChargeIcon);
	}

	private static IEnumerable<IHoverTip> AppendChargeRuleTip(IEnumerable<IHoverTip>? existing)
	{
		if (existing != null)
		{
			foreach (IHoverTip tip in existing)
			{
				yield return tip;
			}
		}

		yield return CreateChargeRuleHoverTip();
	}

	[HarmonyPatch(typeof(DynamicVar), "get_PreviewValue")]
	private static class DoubleChargeWithBattery
	{
		private static bool Prefix(DynamicVar __instance, ref decimal __result)
		{
			if (__instance is not RelicChargeVar)
			{
				return true;
			}

			if (OwnerField(__instance) is not RelicModel { IsCanonical: false, Owner: { } player })
			{
				return true;
			}

			if (!player.Relics.OfType<TheBattery>().Any())
			{
				return true;
			}

			__result = PreviewField(__instance) * 2m;
			return false;
		}
	}

	[HarmonyPatch(typeof(RelicModel), "HoverTips", MethodType.Getter)]
	private static class ChargeRuleHoverTipsPatch
	{
		private static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
		{
			if (ShouldShowChargeRuleTip(__instance))
			{
				__result = AppendChargeRuleTip(__result);
			}
		}
	}

	[HarmonyPatch(typeof(RelicModel), "HoverTipsExcludingRelic", MethodType.Getter)]
	private static class ChargeRuleHoverTipsExcludingRelicPatch
	{
		private static void Postfix(RelicModel __instance, ref IEnumerable<IHoverTip> __result)
		{
			if (ShouldShowChargeRuleTip(__instance))
			{
				__result = AppendChargeRuleTip(__result);
			}
		}
	}
}
