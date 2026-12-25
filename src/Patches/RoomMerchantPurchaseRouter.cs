using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;

namespace BindingOfTheSpire.Patches;

internal static class RoomMerchantPurchaseRouter
{
	[HarmonyPatch(typeof(MerchantSynchronizer), "PurchaseLocalEntry")]
	private static class InterceptSpecialRoomPurchase
	{
		private static bool Prefix(MerchantEntry entry, ref Task<bool> __result)
		{
			if (entry is AngelRelicEntry angelItem)
			{
				__result = angelItem.AttemptBloodPactAsync(IsaacAngelRoom.Instance?.Inventory);
				return false;
			}

			if (entry is PactRelicOffer devilItem)
			{
				__result = devilItem.AttemptBloodPactAsync(IsaacDevilRoom.Instance?.Inventory);
				return false;
			}

			return true;
		}
	}
}
