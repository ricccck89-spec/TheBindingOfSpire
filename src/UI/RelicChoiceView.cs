using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# horizontal relic selection overlay (e.g., Mystery Gift / KeepersGift).
/// </summary>
public sealed class RelicChoiceView : Control, IOverlayScreen, IRelicPickerView
{
	private readonly Player _player;
	private readonly List<RelicModel> _relics;
	private readonly bool _reopenMapOnClose;
	private readonly ColorRect _backdrop;
	private readonly List<RelicPickerTile> _slots = new();
	private RelicPickerTile? _selectedRelic;

	public Control DefaultFocusedControl => _selectedRelic ?? (_slots.Count > 0 ? (Control)_slots[0] : _backdrop);
	public NetScreenType ScreenType => NetScreenType.Room;
	public bool UseSharedBackstop => false;

	private RelicChoiceView(Player player, List<RelicModel> relics, bool reopenMapOnClose)
	{
		_player = player;
		_relics = relics;
		_reopenMapOnClose = reopenMapOnClose;

		Name = "IsaacRelicSelectScreen";
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Stop;

		_backdrop = new ColorRect
		{
			Name = "Backdrop",
			Color = new Color(0.03f, 0.04f, 0.07f, 0.78f),
			MouseFilter = MouseFilterEnum.Stop
		};
		_backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_backdrop);

		Label header = new Label
		{
			Name = "HeaderLabel",
			Text = new LocString("stats_screen", "ISAAC_RELIC_SELECT_SCREEN.title").GetRawText(),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};
		header.SetAnchorsPreset(LayoutPreset.TopWide);
		header.OffsetTop = 180f;
		header.OffsetBottom = 260f;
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
		header.AddThemeFontSizeOverride("font_size", 46);
		header.AddThemeColorOverride("font_color", new Color(0.98f, 0.92f, 0.75f));
		header.AddThemeColorOverride("font_outline_color", Colors.Black);
		header.AddThemeConstantOverride("outline_size", 6);
		AddChild(header);

		for (int i = 0; i < _relics.Count; i++)
		{
			RelicPickerTile slot = RelicPickerTile.Create(this, _relics[i], _relics.Count, i, gridMode: false);
			slot.GlobalPosition = new Vector2(864f, 440f);
			AddChild(slot);
			_slots.Add(slot);
		}
	}

	public static RelicChoiceView Create(Player player, List<RelicModel> relics, bool reopenMapOnClose = false)
	{
		return new RelicChoiceView(player, relics, reopenMapOnClose);
	}

	public void setSelectedRelic(RelicPickerTile selectedRelic)
	{
		_selectedRelic = selectedRelic;
	}

	public void AfterOverlayOpened() { }

	public void AfterOverlayClosed()
	{
		if (_selectedRelic != null)
		{
			RelicModel chosen = _selectedRelic.getRelic().ToMutable();
			TaskHelper.RunSafely(RelicCmd.Obtain(chosen, _player));
			RunManager.Instance.RewardSynchronizer.SyncLocalObtainedRelic(chosen);
			GetParent<NOverlayStack>()?.RemoveChildSafely(this);
		}
		_selectedRelic = null;

		if (_reopenMapOnClose && NMapScreen.Instance is { IsOpen: false } mapScreen)
		{
			mapScreen.Open();
		}
	}

	public void AfterOverlayShown()
	{
		Visible = true;
	}

	public void AfterOverlayHidden()
	{
		Visible = false;
	}
}
