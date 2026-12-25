using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Events;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Harmony integration patches for v2.0.6 consumable mechanics:
/// Credit Card free shop, Soul of the Keeper discount, Ansuz map reveal,
/// Luck Up / Luck Down reward rarity bias, and custom consumable event portraits.
/// </summary>
public static class ConsumableSystemPatches
{
	private static MapCoord? _enteringMapCoord;

	public static void ResetTransientState()
	{
		_enteringMapCoord = null;
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.ModifyMerchantPrice))]
	private static class ModifyMerchantPricePatch
	{
		private static void Postfix(Player player, MerchantEntry entry, ref decimal __result)
		{
			if (player == null)
			{
				return;
			}
			ConsumablePlayerSaveData? pData = ConsumableManager.GetPlayerSaveData(player.NetId, createIfMissing: false);
			if (pData == null)
			{
				return;
			}
			if (pData.CreditCardFreeShopActive)
			{
				__result = 0m;
				return;
			}
			if (pData.KeeperDiscountShopsRemaining > 0 && __result > 0m)
			{
				__result = Math.Floor(__result * 0.75m);
			}
		}
	}

	[HarmonyPatch(typeof(RunManager), "EnterMapCoordInternal")]
	private static class EnterMapCoordInternalCapturePatch
	{
		private static void Prefix(MapCoord coord)
		{
			_enteringMapCoord = coord;
		}
	}

	[HarmonyPatch(typeof(RunManager), "RollRoomTypeFor")]
	private static class RollRoomTypeForAnsuzPatch
	{
		private static bool Prefix(RunManager __instance, MapPointType pointType, IEnumerable<RoomType> blacklist, ref RoomType __result)
		{
			IRunState? runState = __instance.DebugOnlyGetState();
			MapCoord? targetCoord = _enteringMapCoord ?? runState?.CurrentMapCoord;
			_enteringMapCoord = null;
			if (pointType != MapPointType.Unknown || !targetCoord.HasValue)
			{
				return true;
			}
			if (ConsumableManager.TryGetAnsuzRevealedRoomType(runState, targetCoord.Value, out RoomType revealed))
			{
				List<RoomType>? bl = blacklist as List<RoomType> ?? blacklist?.ToList();
				if (bl == null || !bl.Contains(revealed))
				{
					__result = revealed;
					Log.Info($"[IsaacPlugin] Ansuz resolved ? node ({targetCoord.Value.col},{targetCoord.Value.row}) -> {revealed}");
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(NNormalMapPoint), "UpdateIcon")]
	private static class NormalMapPointUpdateIconPatch
	{
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (TestMode.IsOn || __instance.Point == null || __instance.Point.PointType != MapPointType.Unknown)
			{
				return;
			}
			IRunState? runState = AccessTools.Field(typeof(NMapPoint), "_runState")?.GetValue(__instance) as IRunState
				?? RunManager.Instance?.DebugOnlyGetState();
			if (runState == null || runState.VisitedMapCoords.Contains(__instance.Point.coord))
			{
				return;
			}
			if (!ConsumableManager.TryGetAnsuzRevealedRoomType(runState, __instance.Point.coord, out RoomType revealed))
			{
				return;
			}
			string iconPath = NNormalMapPoint.UnknownIconPath(revealed);
			string outlinePath = NNormalMapPoint.UnknownOutlinePath(revealed);
			TextureRect? icon = AccessTools.Field(typeof(NNormalMapPoint), "_icon")?.GetValue(__instance) as TextureRect;
			TextureRect? outline = AccessTools.Field(typeof(NNormalMapPoint), "_outline")?.GetValue(__instance) as TextureRect;
			if (icon != null && !string.IsNullOrEmpty(iconPath) && ResourceLoader.Exists(iconPath))
			{
				icon.Texture = ResourceLoader.Load<Texture2D>(iconPath, null, ResourceLoader.CacheMode.Reuse);
			}
			if (outline != null && !string.IsNullOrEmpty(outlinePath) && ResourceLoader.Exists(outlinePath))
			{
				outline.Texture = ResourceLoader.Load<Texture2D>(outlinePath, null, ResourceLoader.CacheMode.Reuse);
			}
		}
	}

	[HarmonyPatch(typeof(NNormalMapPoint), "OnFocus")]
	private static class NormalMapPointOnFocusPatch
	{
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (TestMode.IsOn || __instance.Point == null || __instance.Point.PointType != MapPointType.Unknown)
			{
				return;
			}
			IRunState? runState = AccessTools.Field(typeof(NMapPoint), "_runState")?.GetValue(__instance) as IRunState
				?? RunManager.Instance?.DebugOnlyGetState();
			if (runState == null || runState.VisitedMapCoords.Contains(__instance.Point.coord))
			{
				return;
			}
			if (!ConsumableManager.TryGetAnsuzRevealedRoomType(runState, __instance.Point.coord, out RoomType revealed))
			{
				return;
			}
			string typeLabel = revealed switch
			{
				RoomType.Shop => "Shop / 商店",
				RoomType.Treasure => "Treasure / 宝箱",
				RoomType.Elite => "Elite / 精英战斗",
				RoomType.Monster => "Monster / 普通战斗",
				_ => "Event / 随机事件"
			};
			TextureRect? icon = AccessTools.Field(typeof(NNormalMapPoint), "_icon")?.GetValue(__instance) as TextureRect;
			Texture2D? tex = icon?.Texture;
			HoverTip tip = new HoverTip(new LocString("potions", "ISAAC_RUNE_ANSUZ.title"), $"[Ansuz] {typeLabel}", tex);
			NHoverTipSet.CreateAndShow(__instance, tip, HoverTipAlignment.Right);
		}
	}

	[HarmonyPatch(typeof(NNormalMapPoint), "OnUnfocus")]
	private static class NormalMapPointOnUnfocusPatch
	{
		private static void Postfix(NNormalMapPoint __instance)
		{
			if (TestMode.IsOff && __instance.Point?.PointType == MapPointType.Unknown)
			{
				NHoverTipSet.Remove(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(RelicFactory), nameof(RelicFactory.RollRarityForReward))]
	private static class RelicRollRarityForRewardLuckPatch
	{
		private static void Postfix(Player player, ref RelicRarity __result)
		{
			if (player == null)
			{
				return;
			}
			ConsumablePlayerSaveData? pData = ConsumableManager.GetPlayerSaveData(player.NetId, createIfMissing: false);
			if (pData == null || pData.PendingRewardQualityBias == 0)
			{
				return;
			}
			if (pData.PendingRewardQualityBias > 0)
			{
				__result = __result switch
				{
					RelicRarity.Common => RelicRarity.Uncommon,
					RelicRarity.Uncommon => RelicRarity.Rare,
					_ => __result
				};
				pData.PendingRewardQualityBias--;
			}
			else
			{
				__result = __result switch
				{
					RelicRarity.Rare => RelicRarity.Uncommon,
					RelicRarity.Uncommon => RelicRarity.Common,
					_ => __result
				};
				pData.PendingRewardQualityBias++;
			}
			Log.Info($"[IsaacPlugin] Luck bias adjusted RelicRarity -> {__result} (remaining bias={pData.PendingRewardQualityBias}).");
		}
	}

	[HarmonyPatch(typeof(CardFactory), "RollForRarity")]
	private static class CardRollForRarityLuckPatch
	{
		private static void Postfix(Player player, CardCreationOptions options, HashSet<CardRarity> allowedRarities, ref CardRarity __result)
		{
			if (player == null || options.Source != CardCreationSource.Encounter)
			{
				return;
			}
			ConsumablePlayerSaveData? pData = ConsumableManager.GetPlayerSaveData(player.NetId, createIfMissing: false);
			if (pData == null || pData.PendingRewardQualityBias == 0)
			{
				return;
			}
			if (pData.PendingRewardQualityBias > 0)
			{
				CardRarity upgraded = __result switch
				{
					CardRarity.Common => CardRarity.Uncommon,
					CardRarity.Uncommon => CardRarity.Rare,
					_ => __result
				};
				if (allowedRarities == null || allowedRarities.Contains(upgraded))
				{
					__result = upgraded;
				}
				pData.PendingRewardQualityBias--;
			}
			else
			{
				CardRarity downgraded = __result switch
				{
					CardRarity.Rare => CardRarity.Uncommon,
					CardRarity.Uncommon => CardRarity.Common,
					_ => __result
				};
				if (allowedRarities == null || allowedRarities.Contains(downgraded))
				{
					__result = downgraded;
				}
				pData.PendingRewardQualityBias++;
			}
		}
	}

	[HarmonyPatch(typeof(EventModel), "InitialPortraitPath", MethodType.Getter)]
	private static class EventInitialPortraitPathPatch
	{
		private static bool Prefix(EventModel __instance, ref string __result)
		{
			if (__instance is IsaacJokerRoom)
			{
				__result = "res://BindingOfTheSpire/consumables/cards/joker.png";
				return false;
			}
			if (__instance is IsaacRedRoom)
			{
				__result = "res://BindingOfTheSpire/consumables/special/cracked_key.png";
				return false;
			}
			if (__instance is IsaacBeggarEvent)
			{
				__result = "res://BindingOfTheSpire/consumables/tarot/judgement.png";
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(NEventRoom), nameof(NEventRoom.Proceed))]
	private static class SubEventProceedPatch
	{
		private static bool Prefix(ref Task __result)
		{
			if (!ConsumableHelpers.HasActiveSubEvent)
			{
				return true;
			}
			IRunState? state = RunManager.Instance?.DebugOnlyGetState();
			if (state?.CurrentRoom is EventRoom er
				&& (er.CanonicalEvent is IsaacRedRoom || er.CanonicalEvent is IsaacBeggarEvent))
			{
				__result = ConsumableHelpers.ExitSubEventRoomAsync();
				return false;
			}
			return true;
		}
	}
}
