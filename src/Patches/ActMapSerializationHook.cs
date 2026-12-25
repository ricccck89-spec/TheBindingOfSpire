using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Patches;

internal static class ActMapSerializationHook
{
	[HarmonyPatch(typeof(SerializableActMap), "FromActMap")]
	private static class IncludePostBossNode
	{
		private static void Postfix(ActMap map, ref SerializableActMap __result)
		{
			MapPoint? extra = map.BossMapPoint?.Children.FirstOrDefault();
			if (extra == null || extra.PointType == MapPointType.Boss)
			{
				return;
			}

			__result.Points.Add(SerializableMapPoint.FromMapPoint(extra));
			__result.GridHeight += 2;
		}
	}
}
