using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.RelicCollection;
using MegaCrit.Sts2.Core.Unlocks;
using MegaCrit.Sts2.addons.mega_text;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Moves all IsaacPlugin relics out of vanilla Slay the Spire 2 relic collection categories
/// (Starter / Common / Uncommon / Rare / Shop / Ancient / Event) into a dedicated
/// "The Binding of Isaac" category in NRelicCollection using the original Isaac character icon.
/// Gameplay drop pools and RelicRarity values remain untouched.
/// </summary>
public static class NRelicCollectionPatch
{
	private static readonly ConditionalWeakTable<NRelicCollection, NRelicCollectionCategory> IsaacCategories = new();

	private static readonly FieldInfo? FieldCollection = AccessTools.Field(typeof(NRelicCollectionCategory), "_collection");
	private static readonly FieldInfo? FieldHeaderLabel = AccessTools.Field(typeof(NRelicCollectionCategory), "_headerLabel");
	private static readonly FieldInfo? FieldSubCategories = AccessTools.Field(typeof(NRelicCollectionCategory), "_subCategories");
	private static readonly FieldInfo? FieldIcon = AccessTools.Field(typeof(NRelicCollectionCategory), "_icon");
	private static readonly MethodInfo? MethodLoadRelicNodes = AccessTools.Method(typeof(NRelicCollectionCategory), "LoadRelicNodes");
	private static readonly MethodInfo? MethodLoadIcon = AccessTools.Method(typeof(NRelicCollectionCategory), "LoadIcon");
	private static readonly FieldInfo? FieldEventCategory = AccessTools.Field(typeof(NRelicCollection), "_event");

	private static readonly string TopLevelCategoryScenePath = SceneHelper.GetScenePath("screens/relic_collection/relic_collection_category");

	internal static bool IsIsaacRelic(RelicModel? relic)
	{
		return relic != null && relic.GetType().Assembly == typeof(IsaacPlugin).Assembly;
	}

	public static IEnumerable<RelicModel> GetNonIsaacRelics()
	{
		return ModelDb.AllRelics.Where(static r => !IsIsaacRelic(r));
	}

	private static string GetIsaacCategoryHeaderText()
	{
		string? lang = LocManager.Instance?.Language;
		if (string.Equals(lang, "zhs", StringComparison.OrdinalIgnoreCase))
		{
			return "[gold][font_size=28][b]以撒的结合：[/b][/font_size][/gold] 收录来自《以撒的结合》的全部遗物与道具。";
		}
		if (string.Equals(lang, "zht", StringComparison.OrdinalIgnoreCase))
		{
			return "[gold][font_size=28][b]以撒的結合：[/b][/font_size][/gold] 收錄來自《以撒的結合》的全部遺物與道具。";
		}
		return "[gold][font_size=28][b]The Binding of Isaac:[/b][/font_size][/gold] Relics and items from The Binding of Isaac.";
	}

	private static NRelicCollectionCategory? EnsureIsaacCategory(NRelicCollection collection)
	{
		if (IsaacCategories.TryGetValue(collection, out NRelicCollectionCategory? existing) &&
			existing != null && GodotObject.IsInstanceValid(existing))
		{
			return existing;
		}

		try
		{
			VBoxContainer? relicsVBox = collection.GetNodeOrNull<VBoxContainer>("%Relics");
			if (relicsVBox == null)
			{
				NRelicCollectionCategory? eventCat = FieldEventCategory?.GetValue(collection) as NRelicCollectionCategory;
				relicsVBox = eventCat?.GetParent() as VBoxContainer;
			}
			if (relicsVBox == null)
			{
				Log.Warn("[IsaacPlugin] NRelicCollectionPatch: could not locate %Relics VBoxContainer.");
				return null;
			}

			PackedScene? scene = null;
			if (ResourceLoader.Exists(TopLevelCategoryScenePath))
			{
				scene = ResourceLoader.Load<PackedScene>(TopLevelCategoryScenePath);
			}
			scene ??= PreloadManager.Cache.GetScene(NRelicCollectionCategory.scenePath);
			if (scene == null)
			{
				Log.Warn("[IsaacPlugin] NRelicCollectionPatch: failed to load RelicCollectionCategory scene.");
				return null;
			}

			NRelicCollectionCategory isaacCat = scene.Instantiate<NRelicCollectionCategory>(PackedScene.GenEditState.Disabled);
			isaacCat.Name = "IsaacCategory";
			relicsVBox.AddChildSafely(isaacCat);
			IsaacCategories.AddOrUpdate(collection, isaacCat);
			return isaacCat;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] NRelicCollectionPatch.EnsureIsaacCategory failed: {ex.Message}");
			return null;
		}
	}

	private static void PopulateIsaacCategory(
		NRelicCollection collection,
		HashSet<RelicModel> seenRelics,
		HashSet<RelicModel> allUnlockedRelics)
	{
		NRelicCollectionCategory? isaacCat = EnsureIsaacCategory(collection);
		if (isaacCat == null || !GodotObject.IsInstanceValid(isaacCat))
		{
			return;
		}

		try
		{
			isaacCat.Modulate = Colors.Transparent;

			if (FieldSubCategories?.GetValue(isaacCat) is List<NRelicCollectionCategory> subCats)
			{
				subCats.Clear();
			}
			FieldCollection?.SetValue(isaacCat, collection);

			if (FieldHeaderLabel?.GetValue(isaacCat) is MegaRichTextLabel headerLabel && GodotObject.IsInstanceValid(headerLabel))
			{
				headerLabel.Text = GetIsaacCategoryHeaderText();
			}

			Texture2D? iconTex = EmbeddedAssetHelper.LoadTexture(AudioClipIds.UI_ISAAC_CATEGORY_ICON);
			if (iconTex != null)
			{
				MethodLoadIcon?.Invoke(isaacCat, new object[] { iconTex });
				if (FieldIcon?.GetValue(isaacCat) is TextureRect iconRect && GodotObject.IsInstanceValid(iconRect))
				{
					iconRect.Texture = iconTex;
					iconRect.Visible = true;
					iconRect.CustomMinimumSize = new Vector2(48f, 48f);
					iconRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
					iconRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
					iconRect.TextureFilter = CanvasItem.TextureFilterEnum.Nearest;
				}
			}

			List<RelicModel> isaacRelics = ModelDb.AllRelics
				.Where(static r => IsIsaacRelic(r))
				.OrderBy(static r => r.Title.GetFormattedText(), LocManager.Instance.StringComparer)
				.ToList();

			MethodLoadRelicNodes?.Invoke(isaacCat, new object[] { isaacRelics, seenRelics, allUnlockedRelics });
			collection.AddRelics(isaacRelics);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] NRelicCollectionPatch.PopulateIsaacCategory failed: {ex.Message}");
		}
	}

	private static void WireIsaacCategoryFocus(NRelicCollection collection, NRelicCollectionCategory isaacCat)
	{
		try
		{
			List<IReadOnlyList<Control>> isaacRows = isaacCat.GetGridItems();
			if (isaacRows.Count == 0)
			{
				return;
			}

			// Find last non-empty vanilla row above IsaacCategory (usually _event, fallback to preceding categories)
			IReadOnlyList<Control>? prevRow = null;
			if (FieldEventCategory?.GetValue(collection) is NRelicCollectionCategory eventCat && GodotObject.IsInstanceValid(eventCat))
			{
				Node? parent = eventCat.GetParent();
				if (parent != null)
				{
					for (int idx = isaacCat.GetIndex() - 1; idx >= 0; idx--)
					{
						if (parent.GetChild(idx) is NRelicCollectionCategory cat)
						{
							List<IReadOnlyList<Control>> rows = cat.GetGridItems();
							if (rows.Count > 0 && rows[^1].Count > 0)
							{
								prevRow = rows[^1];
								break;
							}
						}
					}
				}
			}

			if (prevRow != null)
			{
				IReadOnlyList<Control> firstIsaacRow = isaacRows[0];
				for (int j = 0; j < prevRow.Count; j++)
				{
					Control ctrl = prevRow[j];
					if (GodotObject.IsInstanceValid(ctrl))
					{
						Control target = (j < firstIsaacRow.Count) ? firstIsaacRow[j] : firstIsaacRow[^1];
						if (GodotObject.IsInstanceValid(target))
						{
							ctrl.FocusNeighborBottom = target.GetPath();
						}
					}
				}
			}

			for (int i = 0; i < isaacRows.Count; i++)
			{
				IReadOnlyList<Control> row = isaacRows[i];
				for (int j = 0; j < row.Count; j++)
				{
					Control ctrl = row[j];
					if (!GodotObject.IsInstanceValid(ctrl))
					{
						continue;
					}
					ctrl.FocusNeighborLeft = (j <= 0) ? row[^1].GetPath() : row[j - 1].GetPath();
					ctrl.FocusNeighborRight = (j < row.Count - 1) ? row[j + 1].GetPath() : row[0].GetPath();

					if (i > 0)
					{
						IReadOnlyList<Control> above = isaacRows[i - 1];
						ctrl.FocusNeighborTop = (j < above.Count) ? above[j].GetPath() : above[^1].GetPath();
					}
					else if (prevRow != null)
					{
						ctrl.FocusNeighborTop = (j < prevRow.Count) ? prevRow[j].GetPath() : prevRow[^1].GetPath();
					}
					else
					{
						ctrl.FocusNeighborTop = ctrl.GetPath();
					}

					if (i < isaacRows.Count - 1)
					{
						IReadOnlyList<Control> below = isaacRows[i + 1];
						ctrl.FocusNeighborBottom = (j < below.Count) ? below[j].GetPath() : below[^1].GetPath();
					}
					else
					{
						ctrl.FocusNeighborBottom = ctrl.GetPath();
					}
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] NRelicCollectionPatch.WireIsaacCategoryFocus failed: {ex.Message}");
		}
	}

	private static async Task FinalizeIsaacCategoryAsync(NRelicCollection collection, Task originalTask)
	{
		await originalTask;
		if (!GodotObject.IsInstanceValid(collection))
		{
			return;
		}
		if (IsaacCategories.TryGetValue(collection, out NRelicCollectionCategory? isaacCat) &&
			isaacCat != null && GodotObject.IsInstanceValid(isaacCat))
		{
			WireIsaacCategoryFocus(collection, isaacCat);
			isaacCat.Modulate = Colors.White;
		}
	}

	[HarmonyPatch(typeof(NRelicCollection), "_Ready")]
	public static class PatchReady
	{
		public static void Postfix(NRelicCollection __instance)
		{
			EnsureIsaacCategory(__instance);
		}
	}

	[HarmonyPatch(typeof(NRelicCollection), "LoadRelics")]
	public static class PatchCollectionLoadRelics
	{
		public static void Postfix(NRelicCollection __instance, ref Task __result)
		{
			if (__result != null)
			{
				__result = FinalizeIsaacCategoryAsync(__instance, __result);
			}
		}
	}

	[HarmonyPatch(typeof(NRelicCollection), "ClearRelics")]
	public static class PatchClearRelics
	{
		public static void Postfix(NRelicCollection __instance)
		{
			if (IsaacCategories.TryGetValue(__instance, out NRelicCollectionCategory? isaacCat) &&
				isaacCat != null && GodotObject.IsInstanceValid(isaacCat))
			{
				isaacCat.ClearRelics();
			}
		}
	}

	[HarmonyPatch(typeof(NRelicCollectionCategory), "LoadRelics")]
	public static class PatchCategoryLoadRelics
	{
		private static readonly MethodInfo? AllRelicsGetter = AccessTools.PropertyGetter(typeof(ModelDb), nameof(ModelDb.AllRelics));
		private static readonly MethodInfo? ReplacementGetter = AccessTools.Method(typeof(NRelicCollectionPatch), nameof(GetNonIsaacRelics));

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			if (AllRelicsGetter == null || ReplacementGetter == null)
			{
				return instructions;
			}

			bool replaced = false;
			List<CodeInstruction> codes = new(instructions);
			for (int i = 0; i < codes.Count; i++)
			{
				if (codes[i].Calls(AllRelicsGetter))
				{
					codes[i] = new CodeInstruction(OpCodes.Call, ReplacementGetter);
					replaced = true;
				}
			}

			if (!replaced)
			{
				Log.Warn("[IsaacPlugin] NRelicCollectionPatch: ModelDb.AllRelics getter call not found in NRelicCollectionCategory.LoadRelics.");
			}
			return codes;
		}

		public static void Postfix(
			RelicRarity relicRarity,
			NRelicCollection collection,
			HashSet<RelicModel> seenRelics,
			HashSet<RelicModel> allUnlockedRelics)
		{
			if (relicRarity == RelicRarity.Event)
			{
				PopulateIsaacCategory(collection, seenRelics, allUnlockedRelics);
			}
		}
	}
}
