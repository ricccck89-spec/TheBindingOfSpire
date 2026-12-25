using System.Collections.Generic;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches;

internal static class MerchantProceedHook
{
	private static readonly AccessTools.FieldRef<NMerchantRoom, List<Player>> PlayersField =
		AccessTools.FieldRefAccess<NMerchantRoom, List<Player>>("_players");

	[HarmonyPatch(typeof(NMerchantRoom), "OnProceedButtonReleased")]
	private static class ProceedReleasedPrefix
	{
		private static bool Prefix(NMerchantRoom __instance)
		{
			Player? me = LocalContext.GetMe(PlayersField(__instance));
			if (me?.RunState?.CurrentMapPoint == null || me.RunState.CurrentMapPoint.Children.Count > 0)
			{
				return true;
			}

			__instance.ProceedButton.Disable();
			RunManager.Instance.ActChangeSynchronizer.SetLocalPlayerReady();
			return false;
		}
	}
}
