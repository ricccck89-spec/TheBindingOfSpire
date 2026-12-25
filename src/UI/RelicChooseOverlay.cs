using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Searchable and pool-filterable relic picker overlay used by Death Certificate,
/// The Stairway, and Member Card VIP basement.
/// Pure Godot Control overlay so it works cleanly without external scene files.
/// </summary>
internal static class RelicChooseOverlay
{
	private enum FilterCategory
	{
		All,
		Angel,
		Devil,
		Planetarium,
		Shop,
		Regular
	}

	public static async Task<RelicModel?> PickAsync(
		IReadOnlyList<RelicModel> relics,
		string titleText,
		bool enableFilters = true,
		string? subtitleText = null)
	{
		if (relics == null || relics.Count == 0)
		{
			return null;
		}
		if (TestMode.IsOn || NonInteractiveMode.IsActive || NGame.Instance == null || !GodotObject.IsInstanceValid(NGame.Instance))
		{
			return relics[0];
		}

		HashSet<ModelId> angelIds = new HashSet<ModelId>(IsaacPlugin.BuildAngelPoolSnapshot());
		HashSet<ModelId> devilIds = new HashSet<ModelId>(IsaacPlugin.BuildDevilPoolSnapshot());
		HashSet<ModelId> planetIds = new HashSet<ModelId>(IsaacPlanetarium.GetAllPlanetariumRelics());

		TaskCompletionSource<RelicModel?> tcs = new TaskCompletionSource<RelicModel?>();

		CanvasLayer layer = new CanvasLayer { Layer = 95 };
		ColorRect backdrop = new ColorRect
		{
			Color = new Color(0.03f, 0.03f, 0.06f, 0.86f),
			AnchorRight = 1f,
			AnchorBottom = 1f,
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		layer.AddChild(backdrop);

		PanelContainer panel = new PanelContainer
		{
			AnchorLeft = 0.12f,
			AnchorTop = 0.08f,
			AnchorRight = 0.88f,
			AnchorBottom = 0.90f
		};
		backdrop.AddChild(panel);

		VBoxContainer root = new VBoxContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		root.AddThemeConstantOverride("separation", 8);
		panel.AddChild(root);

		Label title = new Label
		{
			Text = titleText,
			HorizontalAlignment = HorizontalAlignment.Center
		};
		title.AddThemeFontSizeOverride("font_size", 28);
		root.AddChild(title);

		if (!string.IsNullOrEmpty(subtitleText))
		{
			Label sub = new Label
			{
				Text = subtitleText,
				HorizontalAlignment = HorizontalAlignment.Center,
				Modulate = new Color(0.85f, 0.85f, 0.92f, 0.90f)
			};
			sub.AddThemeFontSizeOverride("font_size", 16);
			root.AddChild(sub);
		}

		FilterCategory currentFilter = FilterCategory.All;
		string searchText = string.Empty;

		List<RelicModel> ordered = relics
			.OrderByDescending((RelicModel r) => (int)DevilAngelPoolHelper.GetQualityTier(r.Id))
			.ThenBy((RelicModel r) => SafeTitle(r))
			.ToList();

		ScrollContainer scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
		GridContainer grid = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		grid.AddThemeConstantOverride("h_separation", 10);
		grid.AddThemeConstantOverride("v_separation", 10);
		scroll.AddChild(grid);

		void CloseWith(RelicModel? chosen)
		{
			if (GodotObject.IsInstanceValid(layer))
			{
				layer.QueueFree();
			}
			tcs.TrySetResult(chosen);
		}

		bool MatchesFilter(RelicModel r)
		{
			bool catOk = currentFilter switch
			{
				FilterCategory.Angel => angelIds.Contains(r.Id),
				FilterCategory.Devil => devilIds.Contains(r.Id),
				FilterCategory.Planetarium => planetIds.Contains(r.Id),
				FilterCategory.Shop => r.Rarity == RelicRarity.Shop,
				FilterCategory.Regular => !angelIds.Contains(r.Id) && !devilIds.Contains(r.Id) && !planetIds.Contains(r.Id) && r.Rarity != RelicRarity.Shop,
				_ => true
			};
			if (!catOk)
			{
				return false;
			}
			if (string.IsNullOrWhiteSpace(searchText))
			{
				return true;
			}
			string q = searchText.Trim();
			string t = SafeTitle(r);
			string d = SafeDesc(r);
			return t.Contains(q, StringComparison.OrdinalIgnoreCase) || d.Contains(q, StringComparison.OrdinalIgnoreCase) || r.Id.Entry.Contains(q, StringComparison.OrdinalIgnoreCase);
		}

		void RebuildGrid()
		{
			foreach (Node child in grid.GetChildren())
			{
				grid.RemoveChild(child);
				child.QueueFree();
			}
			foreach (RelicModel relic in ordered)
			{
				if (!MatchesFilter(relic))
				{
					continue;
				}
				RelicModel captured = relic;
				string tierTag = DevilAngelPoolHelper.GetQualityTier(captured.Id).ToString();
				Button btn = new Button
				{
					Text = $"[{tierTag}] {SafeTitle(captured)}",
					TooltipText = SafeDesc(captured),
					CustomMinimumSize = new Vector2(180f, 76f),
					ExpandIcon = true,
					Alignment = HorizontalAlignment.Left
				};
				try
				{
					Texture2D? icon = captured.Icon;
					if (icon != null)
					{
						btn.Icon = icon;
					}
				}
				catch
				{
				}
				btn.Pressed += () => CloseWith(captured);
				grid.AddChild(btn);
			}
		}

		if (enableFilters && relics.Count > 6)
		{
			HBoxContainer filterBar = new HBoxContainer();
			filterBar.AddThemeConstantOverride("separation", 6);
			root.AddChild(filterBar);

			LineEdit searchBox = new LineEdit
			{
				PlaceholderText = "搜索遗物 / Search...",
				SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
				CustomMinimumSize = new Vector2(220f, 36f)
			};
			searchBox.TextChanged += (string newText) =>
			{
				searchText = newText;
				RebuildGrid();
			};
			filterBar.AddChild(searchBox);

			(string Label, FilterCategory Cat)[] buttons =
			{
				("全部/All", FilterCategory.All),
				("天使/Angel", FilterCategory.Angel),
				("恶魔/Devil", FilterCategory.Devil),
				("星象/Planet", FilterCategory.Planetarium),
				("商店/Shop", FilterCategory.Shop),
				("常规/Pool", FilterCategory.Regular)
			};
			foreach (var (label, cat) in buttons)
			{
				FilterCategory capturedCat = cat;
				Button fb = new Button { Text = label, CustomMinimumSize = new Vector2(88f, 36f) };
				fb.Pressed += () =>
				{
					currentFilter = capturedCat;
					RebuildGrid();
				};
				filterBar.AddChild(fb);
			}
		}

		root.AddChild(scroll);
		RebuildGrid();

		Button cancelBtn = new Button { Text = "取消 / Cancel", CustomMinimumSize = new Vector2(0f, 44f) };
		cancelBtn.Pressed += () => CloseWith(null);
		root.AddChild(cancelBtn);

		NGame.Instance.AddChild(layer);
		return await tcs.Task;
	}

	private static string SafeTitle(RelicModel r)
	{
		try { return r.Title.GetFormattedText(); }
		catch { return r.Id.Entry; }
	}

	private static string SafeDesc(RelicModel r)
	{
		try { return r.DynamicDescription.GetFormattedText(); }
		catch { return string.Empty; }
	}
}
