using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Map;

namespace BindingOfTheSpire.Patches;

internal static class PostBossMapPointHook
{
	[HarmonyPatch(typeof(ActMap), "GetPoint", [typeof(int), typeof(int)])]
	private static class ResolveBossChildPrefix
	{
		private static bool Prefix(ActMap __instance, ref MapPoint __result, int col, int row)
		{
			MapPoint? bossNode = __instance.BossMapPoint;
			if (bossNode == null)
			{
				return true;
			}

			MapCoord bossPos = bossNode.coord;
			if (col != bossPos.col || row != bossPos.row + 1)
			{
				return true;
			}

			MapPoint? alignedChild = bossNode.Children.FirstOrDefault(node => node.coord.col == col);
			if (alignedChild == null)
			{
				return true;
			}

			__result = alignedChild;
			return false;
		}
	}
}
