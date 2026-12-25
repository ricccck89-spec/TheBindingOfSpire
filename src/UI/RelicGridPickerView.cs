using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# scrollable grid overlay for selecting a relic from a larger list (e.g., Diplopia / Death Certificate).
/// </summary>
public sealed class RelicGridPickerView : Control, IOverlayScreen, IRelicPickerView
{
	private readonly List<RelicModel> _relics;
	private readonly Action<RelicModel>? _onPicked;
	private readonly TaskCompletionSource<RelicModel> _completionSource = new();
	private readonly ColorRect _backdrop;
	private readonly List<RelicPickerTile> _slots = new();
	private RelicPickerTile? _selectedRelic;

	public Control DefaultFocusedControl => _selectedRelic ?? (_slots.Count > 0 ? (Control)_slots[0] : _backdrop);
	public NetScreenType ScreenType => NetScreenType.Room;
	public bool UseSharedBackstop => false;

	private RelicGridPickerView(List<RelicModel> relics, Action<RelicModel>? afterSelection)
	{
		_relics = relics;
		_onPicked = afterSelection;

		Name = "IsaacRelicGridSelectScreen";
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;

		_backdrop = new ColorRect
		{
			Name = "Backdrop",
			Color = new Color(0.03f, 0.04f, 0.07f, 0.82f),
			MouseFilter = MouseFilterEnum.Stop
		};
		_backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_backdrop);

		VBoxContainer layout = new VBoxContainer
		{
			Name = "Layout",
			MouseFilter = MouseFilterEnum.Ignore
		};
		layout.SetAnchorsPreset(LayoutPreset.FullRect);
		layout.OffsetLeft = 180f;
		layout.OffsetRight = -180f;
		layout.OffsetTop = 100f;
		layout.OffsetBottom = -90f;
		layout.AddThemeConstantOverride("separation", 24);
		AddChild(layout);

		Label header = new Label
		{
			Name = "HeaderLabel",
			Text = new LocString("stats_screen", "ISAAC_RELIC_SELECT_SCREEN.title").GetRawText(),
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};
		Theme? headerTheme = ResourceLoader.Load<Theme>("res://themes/settings_screen_line_header.tres");
		if (headerTheme != null)
		{
			header.Theme = headerTheme;
		}
		Font? font = ResourceLoader.Load<Font>("res://fonts/kreon_regular.ttf");
		if (font != null)
		{
			header.AddThemeFontOverride("font", font);
		}
		header.AddThemeFontSizeOverride("font_size", 42);
		header.AddThemeColorOverride("font_color", new Color(0.98f, 0.92f, 0.75f));
		header.AddThemeColorOverride("font_outline_color", Colors.Black);
		header.AddThemeConstantOverride("outline_size", 5);
		layout.AddChild(header);

		ScrollContainer scroll = new ScrollContainer
		{
			Name = "Scroll",
			SizeFlagsVertical = SizeFlags.ExpandFill,
			SizeFlagsHorizontal = SizeFlags.ExpandFill,
			HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
		};
		layout.AddChild(scroll);

		CenterContainer center = new CenterContainer
		{
			Name = "Center",
			SizeFlagsHorizontal = SizeFlags.ExpandFill
		};
		scroll.AddChild(center);

		GridContainer grid = new GridContainer
		{
			Name = "GridContainer",
			Columns = 7
		};
		grid.AddThemeConstantOverride("h_separation", 24);
		grid.AddThemeConstantOverride("v_separation", 24);
		center.AddChild(grid);

		for (int i = 0; i < _relics.Count; i++)
		{
			RelicPickerTile slot = RelicPickerTile.Create(this, _relics[i], _relics.Count, i, gridMode: true);
			grid.AddChild(slot);
			_slots.Add(slot);
		}

		TreeExiting += () =>
		{
			if (!_completionSource.Task.IsCompleted)
			{
				_completionSource.TrySetCanceled();
			}
		};
	}

	public static RelicGridPickerView Create(List<RelicModel> relics, Action<RelicModel> afterSelection)
	{
		return new RelicGridPickerView(relics, afterSelection);
	}

	public void setSelectedRelic(RelicPickerTile selectedRelic)
	{
		_selectedRelic = selectedRelic;
	}

	public Task<RelicModel> RelicSelected() => _completionSource.Task;

	public void AfterOverlayOpened() { }

	public void AfterOverlayClosed()
	{
		if (_selectedRelic != null)
		{
			RelicModel picked = _selectedRelic.getRelic();
			_onPicked?.Invoke(picked);
			_completionSource.TrySetResult(picked);
		}
		else if (!_completionSource.Task.IsCompleted)
		{
			_completionSource.TrySetCanceled();
		}
		GetParent<NOverlayStack>()?.RemoveChildSafely(this);
		_selectedRelic = null;
	}

	public void AfterOverlayShown() { }
	public void AfterOverlayHidden() { }
}
