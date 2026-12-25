using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# selectable relic tile used in both horizontal choice and grid overlays.
/// </summary>
public sealed class RelicPickerTile : Control
{
	private readonly RelicModel _relic;
	private readonly IRelicPickerView _screen;
	private readonly int _totalCount;
	private readonly int _index;
	private readonly bool _gridMode;

	private readonly TextureRect _iconRect;
	private readonly Label _titleLabel;
	private GpuParticles2D? _rarityGlow;
	private Tween? _tween;

	public RelicModel getRelic() => _relic;

	private RelicPickerTile(IRelicPickerView screen, RelicModel relic, int totalCount, int slotIndex, bool gridMode)
	{
		_screen = screen;
		_relic = relic;
		_totalCount = totalCount;
		_index = slotIndex;
		_gridMode = gridMode;

		Name = $"RelicSlot_{slotIndex}";
		CustomMinimumSize = gridMode ? new Vector2(180f, 180f) : new Vector2(192f, 210f);
		Size = CustomMinimumSize;
		MouseFilter = MouseFilterEnum.Stop;
		FocusMode = FocusModeEnum.All;

		_iconRect = new TextureRect
		{
			Name = "Icon",
			Texture = relic.Icon,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(136f, 136f),
			Size = new Vector2(136f, 136f),
			Position = new Vector2((CustomMinimumSize.X - 136f) * 0.5f, 10f),
			PivotOffset = new Vector2(68f, 68f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_iconRect);

		_titleLabel = new Label
		{
			Name = "RelicName",
			Text = relic.Title.GetRawText(),
			HorizontalAlignment = HorizontalAlignment.Center,
			VerticalAlignment = VerticalAlignment.Top,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			Position = new Vector2(4f, 152f),
			Size = new Vector2(CustomMinimumSize.X - 8f, 52f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		Theme? btnTheme = ResourceLoader.Load<Theme>("res://themes/main_menu_text_button.tres");
		if (btnTheme != null)
		{
			_titleLabel.Theme = btnTheme;
		}
		Font? font = ResourceLoader.Load<Font>("res://fonts/kreon_regular.ttf");
		if (font != null)
		{
			_titleLabel.AddThemeFontOverride("font", font);
		}
		_titleLabel.AddThemeFontSizeOverride("font_size", 22);
		_titleLabel.AddThemeColorOverride("font_color", new Color(0.96f, 0.94f, 0.88f));
		_titleLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
		_titleLabel.AddThemeConstantOverride("outline_size", 4);
		AddChild(_titleLabel);

		if (!gridMode)
		{
			string? glowPath = relic.Rarity switch
			{
				RelicRarity.Uncommon => SceneHelper.GetScenePath("vfx/uncommon_glow_vfx"),
				RelicRarity.Rare => SceneHelper.GetScenePath("vfx/rare_glow_vfx"),
				_ => null
			};
			if (glowPath != null && ResourceLoader.Exists(glowPath))
			{
				_rarityGlow = PreloadManager.Cache.GetScene(glowPath).Instantiate<GpuParticles2D>(PackedScene.GenEditState.Disabled);
				_rarityGlow.Scale = Vector2.Zero;
				_rarityGlow.Position = _iconRect.Position + new Vector2(68f, 68f);
				AddChild(_rarityGlow);
				MoveChild(_rarityGlow, 0);
			}
		}

		MouseEntered += onHovered;
		MouseExited += onUnhovered;
		GuiInput += onGuiInput;
		Ready += OnSlotReady;
		TreeExiting += () => _tween?.Kill();
	}

	public static RelicPickerTile Create(IRelicPickerView relicSelectScreen, RelicModel relicModel, int relicSize, int slotIndex, bool gridMode)
	{
		return new RelicPickerTile(relicSelectScreen, relicModel, relicSize, slotIndex, gridMode);
	}

	private void OnSlotReady()
	{
		if (_gridMode || GetParent() == null)
		{
			return;
		}

		float viewportW = GetViewportRect().Size.X;
		if (viewportW <= 0f)
		{
			viewportW = 1920f;
		}
		float spacing = 320f;
		float startX = (viewportW - (_totalCount - 1) * spacing) * 0.5f - Size.X * 0.5f;
		float targetX = startX + _index * spacing;

		_tween?.Kill();
		_tween = GetParent().CreateTween().SetParallel();
		_tween.TweenProperty(this, "global_position:x", targetX, 0.65)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);

		if (_rarityGlow != null && GodotObject.IsInstanceValid(_rarityGlow))
		{
			_rarityGlow.Visible = true;
			_rarityGlow.Modulate = StsColors.transparentWhite;
			_tween.TweenProperty(_rarityGlow, "modulate", Colors.White, 0.25);
			_tween.TweenProperty(_rarityGlow, "scale", new Vector2(1.3f, 1.3f), 0.45)
				.SetEase(Tween.EaseType.Out)
				.SetTrans(Tween.TransitionType.Expo);
		}
	}

	public void onHovered()
	{
		_screen.setSelectedRelic(this);
		_tween?.Kill();
		_tween = CreateTween();
		_tween.TweenProperty(_iconRect, "scale", new Vector2(1.22f, 1.22f), 0.06);
		NHoverTipSet.CreateAndShow(this, _relic.HoverTips).SetAlignment(this, HoverTipAlignment.Right);
	}

	public void onUnhovered()
	{
		_tween?.Kill();
		_tween = CreateTween();
		_tween.TweenProperty(_iconRect, "scale", Vector2.One, 0.35)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Expo);
		NHoverTipSet.Remove(this);
	}

	public void onGuiInput(InputEvent inputEvent)
	{
		if (inputEvent is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			_screen.setSelectedRelic(this);
			NOverlayStack.Instance.Remove((IOverlayScreen)_screen);
		}
	}
}
