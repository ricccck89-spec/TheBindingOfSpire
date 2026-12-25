using System;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Intercepts NMerchantSlot lifecycle & focus animations for pure-C# PactRelicWidget slots.
/// </summary>
public static class ShopSlotDisplayHook
{
	[HarmonyPatch(typeof(NMerchantSlot), "_Ready")]
	public static class PatchReady
	{
		public static bool Prefix(NMerchantSlot __instance)
		{
			return __instance is not PactRelicWidget;
		}
	}

	[HarmonyPatch(typeof(NMerchantSlot), "OnFocus")]
	public static class PatchOnFocus
	{
		public static bool Prefix(NMerchantSlot __instance)
		{
			if (__instance is not PactRelicWidget)
			{
				return true;
			}
			AccessTools.Field(typeof(NMerchantSlot), "_isHovered")?.SetValue(__instance, true);
			(AccessTools.Field(typeof(NMerchantSlot), "_hoverTween")?.GetValue(__instance) as Tween)?.Kill();
			__instance.Scale = Vector2.One * 1.18f;
			AccessTools.Method(typeof(NMerchantSlot), "CreateHoverTip", Array.Empty<Type>())?.Invoke(__instance, Array.Empty<object>());
			__instance.EmitSignal(NMerchantSlot.SignalName.Hovered, __instance);
			return false;
		}
	}

	[HarmonyPatch(typeof(NMerchantSlot), "OnUnfocus")]
	public static class PatchOnUnfocus
	{
		public static bool Prefix(NMerchantSlot __instance)
		{
			if (__instance is not PactRelicWidget)
			{
				return true;
			}
			AccessTools.Field(typeof(NMerchantSlot), "_isHovered")?.SetValue(__instance, false);
			(AccessTools.Field(typeof(NMerchantSlot), "_hoverTween")?.GetValue(__instance) as Tween)?.Kill();
			Tween tween = __instance.CreateTween();
			AccessTools.Field(typeof(NMerchantSlot), "_hoverTween")?.SetValue(__instance, tween);
			tween.TweenProperty(__instance, "scale", Vector2.One, 0.35)
				.SetEase(Tween.EaseType.Out)
				.SetTrans(Tween.TransitionType.Expo);
			AccessTools.Method(typeof(NMerchantSlot), "ClearHoverTip", Array.Empty<Type>())?.Invoke(__instance, Array.Empty<object>());
			__instance.EmitSignal(NMerchantSlot.SignalName.Unhovered, __instance);
			return false;
		}
	}
}
