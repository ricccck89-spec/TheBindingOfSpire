using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Consumables.Pills;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Harmony integration patches scoped strictly to <see cref="IsaacConsumable"/> instances.
/// Vanilla <see cref="PotionModel"/> behavior remains untouched.
/// </summary>
public static class ConsumablePotionPatch
{
	private static string ResolveImagePath(IsaacConsumable consumable)
	{
		if (!string.IsNullOrEmpty(consumable.CustomIconPath) && ResourceLoader.Exists(consumable.CustomIconPath))
		{
			return consumable.CustomIconPath;
		}
		string largeAlias = ImageHelper.GetImagePath("potions/large/" + consumable.Id.Entry.ToLowerInvariant() + ".png");
		if (ResourceLoader.Exists(largeAlias))
		{
			return largeAlias;
		}
		return consumable.CustomIconPath;
	}

	private static Texture2D? LoadTextureWithFallback(IsaacConsumable consumable)
	{
		string customPath = consumable.CustomIconPath;
		Texture2D? embedded = EmbeddedAssetHelper.LoadConsumableTexture(customPath);
		if (embedded != null)
		{
			return embedded;
		}
		if (!string.IsNullOrEmpty(customPath) && ResourceLoader.Exists(customPath))
		{
			Texture2D? tex = ResourceLoader.Load<Texture2D>(customPath, null, ResourceLoader.CacheMode.Reuse);
			if (tex != null)
			{
				return tex;
			}
		}
		string largeAlias = ImageHelper.GetImagePath("potions/large/" + consumable.Id.Entry.ToLowerInvariant() + ".png");
		if (ResourceLoader.Exists(largeAlias))
		{
			Texture2D? tex = ResourceLoader.Load<Texture2D>(largeAlias, null, ResourceLoader.CacheMode.Reuse);
			if (tex != null)
			{
				return tex;
			}
		}
		Log.Warn($"[IsaacPlugin] Consumable icon fallback to missing_potion for {consumable.Id.Entry} ({customPath})");
		string fallback = ImageHelper.GetImagePath("potions/missing_potion.png");
		return ResourceLoader.Load<Texture2D>(fallback, null, ResourceLoader.CacheMode.Reuse);
	}

	[HarmonyPatch(typeof(PotionModel), "PackedImagePath", MethodType.Getter)]
	public static class PackedImagePathPatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref string __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = ResolveImagePath(consumable);
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.ImagePath), MethodType.Getter)]
	public static class ImagePathPatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref string __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = ResolveImagePath(consumable);
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.Image), MethodType.Getter)]
	public static class ImagePatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref Texture2D __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				Texture2D? tex = LoadTextureWithFallback(consumable);
				if (tex != null)
				{
					__result = tex;
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), "PackedOutlinePath", MethodType.Getter)]
	public static class PackedOutlinePathPatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref string? __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = !string.IsNullOrEmpty(consumable.CustomOutlinePath) && ResourceLoader.Exists(consumable.CustomOutlinePath)
					? consumable.CustomOutlinePath
					: null;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.OutlinePath), MethodType.Getter)]
	public static class OutlinePathPatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref string? __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = !string.IsNullOrEmpty(consumable.CustomOutlinePath) && ResourceLoader.Exists(consumable.CustomOutlinePath)
					? consumable.CustomOutlinePath
					: null;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.Outline), MethodType.Getter)]
	public static class OutlinePatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref Texture2D? __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = !string.IsNullOrEmpty(consumable.CustomOutlinePath) && ResourceLoader.Exists(consumable.CustomOutlinePath)
					? ResourceLoader.Load<Texture2D>(consumable.CustomOutlinePath, null, ResourceLoader.CacheMode.Reuse)
					: null;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.LargeImagePath), MethodType.Getter)]
	public static class LargeImagePathPatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref string __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = ResolveImagePath(consumable);
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.LargeImage), MethodType.Getter)]
	public static class LargeImagePatch
	{
		[HarmonyPriority(Priority.First)]
		private static bool Prefix(PotionModel __instance, ref Texture2D __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				Texture2D? tex = LoadTextureWithFallback(consumable);
				if (tex != null)
				{
					__result = tex;
					return false;
				}
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.Title), MethodType.Getter)]
	private static class TitlePatch
	{
		private static void Postfix(PotionModel __instance, ref LocString __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				LocString? custom = consumable.GetCustomTitle();
				if (custom != null)
				{
					__result = custom;
				}
			}
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.DynamicDescription), MethodType.Getter)]
	private static class DynamicDescriptionPatch
	{
		private static void Postfix(PotionModel __instance, ref LocString __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				LocString? custom = consumable.GetCustomDescription();
				if (custom != null)
				{
					__result = custom;
				}
			}
		}
	}

	[HarmonyPatch(typeof(PotionModel), nameof(PotionModel.OnUseWrapper), new[] { typeof(PlayerChoiceContext), typeof(Creature) })]
	private static class OnUseWrapperPatch
	{
		private static void Prefix(PotionModel __instance, PlayerChoiceContext choiceContext)
		{
			if (__instance is IsaacConsumable consumable && consumable.IsMutable)
			{
				consumable.LastExecutionSucceeded = false;
				consumable.UseSoundPlayedThisUse = false;
				consumable.CurrentUseAction = (choiceContext as GameActionPlayerChoiceContext)?.Action;
				consumable.LastSlotIndex = consumable.Owner != null
					? consumable.Owner.GetPotionSlotIndex(consumable)
					: -1;
			}
		}

		private static void Postfix(PotionModel __instance, ref Task __result)
		{
			if (__instance is IsaacConsumable consumable)
			{
				__result = HandleConsumablePostUse(__result, consumable);
			}
		}

		private static async Task HandleConsumablePostUse(Task innerTask, IsaacConsumable consumable)
		{
			try
			{
				await innerTask;
			}
			catch (Exception ex)
			{
				Log.Error($"[IsaacPlugin] Consumable OnUseWrapper threw for {consumable.Id.Entry}: {ex}");
				consumable.LastExecutionSucceeded = false;
			}
			finally
			{
				consumable.CurrentUseAction = null;
			}

			Player? owner = consumable.Owner;
			if (owner == null || consumable.LastSlotIndex < 0)
			{
				return;
			}

			if (consumable.ShouldRestoreAfterUse() && !owner.Creature.IsDead)
			{
				int targetSlot = consumable.LastSlotIndex < owner.PotionSlots.Count && owner.PotionSlots[consumable.LastSlotIndex] == null
					? consumable.LastSlotIndex
					: -1;
				IsaacConsumable restored = (IsaacConsumable)consumable.CanonicalInstance.ToMutable();
				restored.RuntimeState = consumable.RuntimeState.Clone();
				PotionProcureResult procure = owner.AddPotionInternal(restored, targetSlot);
				if (procure.success)
				{
					int actualSlot = owner.GetPotionSlotIndex(restored);
					if (actualSlot >= 0)
					{
						ConsumableManager.SaveSlotState(owner, actualSlot, restored);
					}
					Log.Info($"[IsaacPlugin] Preserved/restored consumable {restored.Id.Entry} into slot {actualSlot}.");
				}
				else
				{
					ConsumableManager.ClearSlotState(owner.NetId, consumable.LastSlotIndex);
				}
			}
			else
			{
				ConsumableManager.ClearSlotState(owner.NetId, consumable.LastSlotIndex);
				await consumable.OnAfterConsumedAsync(owner);
			}
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.AddPotionInternal), new[] { typeof(PotionModel), typeof(int), typeof(bool) })]
	private static class AddPotionInternalPatch
	{
		private static void Postfix(Player __instance, PotionModel potion, ref PotionProcureResult __result)
		{
			if (__result.success && potion is IsaacConsumable consumable)
			{
				int slotIndex = __instance.GetPotionSlotIndex(consumable);
				if (slotIndex >= 0)
				{
					ConsumableManager.SaveSlotState(__instance, slotIndex, consumable);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), nameof(Player.DiscardPotionInternal), new[] { typeof(PotionModel), typeof(bool) })]
	private static class DiscardPotionInternalPatch
	{
		private static void Prefix(Player __instance, PotionModel potion)
		{
			if (potion is IsaacConsumable)
			{
				int slotIndex = __instance.GetPotionSlotIndex(potion);
				if (slotIndex >= 0)
				{
					ConsumableManager.ClearSlotState(__instance.NetId, slotIndex);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "LoadPotions", new[] { typeof(List<SerializablePotion>), typeof(bool) })]
	private static class LoadPotionsPatch
	{
		private static void Postfix(Player __instance)
		{
			ConsumableManager.RestoreSlotStatesForPlayer(__instance);
		}
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.BeforeCombatStart), new[] { typeof(IRunState), typeof(ICombatState) })]
	private static class BeforeCombatStartPatch
	{
		private static void Postfix(IRunState runState, ICombatState? combatState, ref Task __result)
		{
			__result = AppendBeforeCombatStart(__result, runState, combatState);
		}

		private static async Task AppendBeforeCombatStart(Task innerTask, IRunState runState, ICombatState? combatState)
		{
			await innerTask;
			await ConsumableManager.OnBeforeCombatStartAsync(runState, combatState);
		}
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterCombatEnd), new[] { typeof(IRunState), typeof(ICombatState), typeof(CombatRoom) })]
	private static class AfterCombatEndPatch
	{
		private static void Postfix(IRunState runState, ICombatState? combatState, CombatRoom room, ref Task __result)
		{
			__result = AppendAfterCombatEnd(__result, runState, combatState, room);
		}

		private static async Task AppendAfterCombatEnd(Task innerTask, IRunState runState, ICombatState? combatState, CombatRoom room)
		{
			await innerTask;
			await ConsumableManager.OnAfterCombatEndAsync(runState, combatState, room);
		}
	}

	[HarmonyPatch(typeof(Hook), nameof(Hook.AfterRoomEntered), new[] { typeof(IRunState), typeof(AbstractRoom) })]
	private static class AfterRoomEnteredPatch
	{
		private static void Postfix(IRunState runState, AbstractRoom room, ref Task __result)
		{
			__result = AppendAfterRoomEntered(__result, runState, room);
		}

		private static async Task AppendAfterRoomEntered(Task innerTask, IRunState runState, AbstractRoom room)
		{
			await innerTask;
			await ConsumableManager.OnAfterRoomEnteredAsync(runState, room);
		}
	}

	[HarmonyPatch(typeof(EncounterModel), nameof(EncounterModel.ShouldGiveRewards), MethodType.Getter)]
	private static class EncounterShouldGiveRewardsPatch
	{
		private static void Postfix(EncounterModel __instance, ref bool __result)
		{
			if (__result && ConsumableHelpers.IsEncounterFled(__instance))
			{
				__result = false;
			}
		}
	}

	/// <summary>
	/// Caps Isaac consumables to a fixed 25% share of random potion rolls so adding 120+ Isaac
	/// consumables never crowds out vanilla potions. Vanilla potions keep standard rarity filtering;
	/// Isaac consumables ignore PotionRarity when picking within the pool and roll by category weight
	/// first, then by <see cref="IsaacConsumable.DropWeight"/> inside that category (uniform for all
	/// tarot/playing cards, runes, soul stones, and special items; weighted for normal/horse/gold pills).
	/// Uses the caller's deterministic <see cref="Rng"/>.
	/// </summary>
	[HarmonyPatch(typeof(PotionFactory), "CreateRandomPotions", new[] { typeof(IEnumerable<PotionModel>), typeof(int), typeof(Rng) })]
	private static class PotionFactoryCreateRandomPotionsPatch
	{
		private const float IsaacConsumableShare = 0.25f;
		private const float RareThreshold = 0.10f;
		private const float UncommonThreshold = 0.35f;

		private static int GetCategoryWeight(ConsumableCategory category) => category switch
		{
			ConsumableCategory.Pill => 32,
			ConsumableCategory.Tarot => 26,
			ConsumableCategory.Card => 16,
			ConsumableCategory.SoulStone => 12,
			ConsumableCategory.Rune => 10,
			ConsumableCategory.Special => 4,
			_ => 10
		};

		private static PotionModel PickByDropWeight(List<IsaacConsumable> pool, Rng rng)
		{
			int totalWeight = 0;
			for (int i = 0; i < pool.Count; i++)
			{
				totalWeight += Math.Max(1, pool[i].DropWeight);
			}
			if (totalWeight <= 0)
			{
				return rng.NextItem(pool);
			}
			int roll = rng.NextInt(0, totalWeight);
			int cumulative = 0;
			for (int i = 0; i < pool.Count; i++)
			{
				cumulative += Math.Max(1, pool[i].DropWeight);
				if (roll < cumulative)
				{
					return pool[i];
				}
			}
			return pool[pool.Count - 1];
		}

		private static ConsumableCategory PickCategoryByWeight(List<ConsumableCategory> categories, Rng rng)
		{
			int totalWeight = 0;
			for (int i = 0; i < categories.Count; i++)
			{
				totalWeight += GetCategoryWeight(categories[i]);
			}
			int roll = rng.NextInt(0, totalWeight);
			int cumulative = 0;
			for (int i = 0; i < categories.Count; i++)
			{
				cumulative += GetCategoryWeight(categories[i]);
				if (roll < cumulative)
				{
					return categories[i];
				}
			}
			return categories[categories.Count - 1];
		}

		private static bool Prefix(IEnumerable<PotionModel> options, int count, Rng rng, ref IEnumerable<PotionModel> __result)
		{
			if (options == null || rng == null || count <= 0)
			{
				return true;
			}

			List<PotionModel> remaining = options.ToList();
			if (remaining.Count == 0)
			{
				return true;
			}

			bool hasIsaac = false;
			bool hasVanilla = false;
			for (int i = 0; i < remaining.Count; i++)
			{
				if (remaining[i] is IsaacConsumable)
				{
					hasIsaac = true;
				}
				else
				{
					hasVanilla = true;
				}
				if (hasIsaac && hasVanilla)
				{
					break;
				}
			}

			if (!hasIsaac || !hasVanilla)
			{
				return true;
			}

			List<PotionModel> picked = new List<PotionModel>(count);
			for (int i = 0; i < count && remaining.Count > 0; i++)
			{
				List<IsaacConsumable> allIsaacPool = new List<IsaacConsumable>();
				List<PotionModel> allVanillaPool = new List<PotionModel>();
				for (int j = 0; j < remaining.Count; j++)
				{
					if (remaining[j] is IsaacConsumable ic)
					{
						allIsaacPool.Add(ic);
					}
					else
					{
						allVanillaPool.Add(remaining[j]);
					}
				}

				bool pickIsaac;
				if (allIsaacPool.Count > 0 && allVanillaPool.Count > 0)
				{
					pickIsaac = rng.NextFloat() < IsaacConsumableShare;
				}
				else
				{
					pickIsaac = allIsaacPool.Count > 0;
				}

				PotionModel selected;
				if (pickIsaac)
				{
					List<ConsumableCategory> categories = allIsaacPool
						.Select((IsaacConsumable p) => p.Category)
						.Distinct()
						.OrderBy((ConsumableCategory c) => (int)c)
						.ToList();
					ConsumableCategory pickedCat = categories.Count > 1
						? PickCategoryByWeight(categories, rng)
						: categories[0];
					List<IsaacConsumable> categoryPool = allIsaacPool
						.Where((IsaacConsumable p) => p.Category == pickedCat)
						.ToList();
					selected = PickByDropWeight(categoryPool, rng);
				}
				else
				{
					float rarityRoll = rng.NextFloat();
					PotionRarity rarity = rarityRoll < RareThreshold
						? PotionRarity.Rare
						: (rarityRoll < UncommonThreshold ? PotionRarity.Uncommon : PotionRarity.Common);

					List<PotionModel> vanillaRarityPool = allVanillaPool
						.Where((PotionModel p) => p.Rarity == rarity)
						.ToList();
					selected = rng.NextItem(vanillaRarityPool.Count > 0 ? vanillaRarityPool : allVanillaPool);
				}

				picked.Add(selected);
				remaining.Remove(selected);
			}

			__result = picked;
			return false;
		}
	}
}
