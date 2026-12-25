using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Patches;

internal static class BatteryChargePreviewHook
{
	private static readonly AccessTools.FieldRef<DynamicVar, AbstractModel?> OwnerField =
		AccessTools.FieldRefAccess<DynamicVar, AbstractModel?>("_owner");
	private static readonly AccessTools.FieldRef<DynamicVar, decimal> PreviewField =
		AccessTools.FieldRefAccess<DynamicVar, decimal>("_previewValue");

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
}
