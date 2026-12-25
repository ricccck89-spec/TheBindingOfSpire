using HarmonyLib;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Patches;

public class CombatRoomLifecycleHook
{
	[HarmonyPatch(typeof(CombatRoom), "StartPreFinishedCombat")]
	public static class PatchStartPreFinishedCombat
	{
		public static void Postfix(CombatRoom __instance)
		{
			IsaacPlugin.HandleBossVictoryRoll(__instance);
		}
	}
}
