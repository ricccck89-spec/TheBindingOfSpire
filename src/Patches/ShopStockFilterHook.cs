using System;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Intercepts NMerchantInventory lifecycle & purchase hooks for our pure-C# SanctumStockView.
/// </summary>
public static class ShopStockFilterHook
{
	[HarmonyPatch(typeof(NMerchantInventory), "_Ready")]
	public static class PatchReady
	{
		public static bool Prefix(NMerchantInventory __instance)
		{
			return __instance is not SanctumStockView;
		}
	}

	[HarmonyPatch(typeof(NMerchantInventory), "OnPurchaseCompleted")]
	public static class PatchOnPurchaseCompleted
	{
		public static bool Prefix(NMerchantInventory __instance, PurchaseStatus status, MerchantEntry entry)
		{
			if (__instance is not SanctumStockView devilInv)
			{
				return true;
			}

			AccessTools.Method(typeof(NMerchantInventory), "UpdateNavigation", Array.Empty<Type>())
				?.Invoke(__instance, Array.Empty<object>());

			NMerchantSlot[] slots = devilInv.GetDevilRelicSlots().Cast<NMerchantSlot>().ToArray();
			NMerchantSlot? boughtSlot = slots.FirstOrDefault(s => s.Entry == entry);
			if (boughtSlot != null)
			{
				slots.Where(s => s.Visible && s != boughtSlot)
					.MinBy(s => (s.GlobalPosition - boughtSlot.GlobalPosition).Length())
					?.TryGrabFocus();
			}

			string sfxPath = entry is AngelRelicEntry
				? "res://BindingOfTheSpire/audio/sfx/choir.wav"
				: "res://BindingOfTheSpire/audio/sfx/death_skull_dying.wav";
			AudioPlaybackService.Instance?.PlaySound(sfxPath, entry is AngelRelicEntry ? 0.7f : 1f);
			return false;
		}
	}
}
