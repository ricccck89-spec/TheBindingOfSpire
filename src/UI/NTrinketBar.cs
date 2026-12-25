using System;
using BindingOfTheSpire.Trinkets;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.HoverTips;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# controller for the TopBar trinket slot UI.
/// Builds native Godot nodes directly in its constructor (without relying on Godot C# _Ready source generation).
/// </summary>
public sealed class NTrinketBar
{
	public const string ContainerName = "IsaacTrinketBar";

	private static readonly Color EmptyBorderColor = new Color(0.55f, 0.60f, 0.68f, 0.48f);
	private static readonly Color EquippedBorderColor = new Color(0.92f, 0.76f, 0.34f, 0.94f);
	private static readonly Color GoldenBorderColor = new Color(1.00f, 0.88f, 0.42f, 1.00f);
	private static readonly Color EmptyBgColor = new Color(0.06f, 0.08f, 0.12f, 0.62f);
	private static readonly Color EquippedBgColor = new Color(0.11f, 0.13f, 0.18f, 0.84f);

	public MarginContainer Root { get; }

	private readonly PanelContainer _slotPanel;
	private readonly TextureRect _iconRect;
	private readonly StyleBoxFlat _slotStyle;
	private Tween? _feedbackTween;
	private Player? _boundPlayer;
	private string? _lastRenderedId;
	private bool _lastRenderedGolden;
	private bool _hasRenderedOnce;
	private bool _isHovered;

	public bool IsValid => GodotObject.IsInstanceValid(Root) && GodotObject.IsInstanceValid(_slotPanel) && GodotObject.IsInstanceValid(_iconRect);

	public NTrinketBar()
	{
		Root = new MarginContainer
		{
			Name = ContainerName,
			CustomMinimumSize = new Vector2(68f, 80f),
			LayoutMode = 2,
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		Root.AddThemeConstantOverride("margin_left", 8);
		Root.AddThemeConstantOverride("margin_right", 6);
		Root.AddThemeConstantOverride("margin_top", 14);
		Root.AddThemeConstantOverride("margin_bottom", 14);

		HBoxContainer hbox = new HBoxContainer
		{
			Name = "HBox",
			LayoutMode = 2,
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		hbox.AddThemeConstantOverride("separation", 10);
		Root.AddChild(hbox);

		ColorRect divider = new ColorRect
		{
			Name = "Divider",
			CustomMinimumSize = new Vector2(2f, 34f),
			Color = new Color(0.75f, 0.78f, 0.86f, 0.28f),
			LayoutMode = 2,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		hbox.AddChild(divider);

		_slotStyle = new StyleBoxFlat
		{
			BgColor = EmptyBgColor,
			BorderColor = EmptyBorderColor,
			BorderWidthLeft = 2,
			BorderWidthTop = 2,
			BorderWidthRight = 2,
			BorderWidthBottom = 2,
			CornerRadiusTopLeft = 8,
			CornerRadiusTopRight = 8,
			CornerRadiusBottomLeft = 8,
			CornerRadiusBottomRight = 8
		};

		_slotPanel = new PanelContainer
		{
			Name = "SlotPanel",
			CustomMinimumSize = new Vector2(52f, 52f),
			PivotOffset = new Vector2(26f, 26f),
			LayoutMode = 2,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_slotPanel.AddThemeStyleboxOverride("panel", _slotStyle);

		CenterContainer center = new CenterContainer
		{
			Name = "Center",
			LayoutMode = 2,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_slotPanel.AddChild(center);

		_iconRect = new TextureRect
		{
			Name = "TrinketIcon",
			CustomMinimumSize = new Vector2(36f, 36f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			LayoutMode = 2,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		center.AddChild(_iconRect);

		Root.MouseEntered += () =>
		{
			_isHovered = true;
			ShowHoverTip();
		};
		Root.MouseExited += () =>
		{
			_isHovered = false;
			HideHoverTip();
		};
		Root.TreeExiting += () =>
		{
			_isHovered = false;
			HideHoverTip();
		};
		Root.GuiInput += OnSlotGuiInput;

		hbox.AddChild(_slotPanel);
	}

	public void Refresh(Player? player, bool playFeedback = false, bool force = false)
	{
		if (!IsValid)
		{
			return;
		}

		_boundPlayer = player;
		TrinketSlotState? equipped = TrinketManager.GetEquippedTrinket(player);
		string? currentId = equipped?.Definition.Id;
		bool currentGolden = equipped?.RuntimeState.IsGolden ?? false;

		if (!force && _hasRenderedOnce && string.Equals(currentId, _lastRenderedId, StringComparison.Ordinal) && currentGolden == _lastRenderedGolden)
		{
			if (playFeedback)
			{
				PlayFeedbackPulse();
			}
			return;
		}

		_hasRenderedOnce = true;
		_lastRenderedId = currentId;
		_lastRenderedGolden = currentGolden;

		if (equipped == null)
		{
			_iconRect.Texture = EmbeddedAssetHelper.LoadTexture("trinket_empty_slot.png");
			_iconRect.Modulate = new Color(1f, 1f, 1f, 0.58f);
			_slotStyle.BgColor = EmptyBgColor;
			_slotStyle.BorderColor = EmptyBorderColor;
		}
		else
		{
			_iconRect.Texture = equipped.Definition.LoadIcon() ?? EmbeddedAssetHelper.LoadTexture("trinket_empty_slot.png");
			_iconRect.Modulate = Colors.White;
			_slotStyle.BgColor = EquippedBgColor;
			_slotStyle.BorderColor = currentGolden ? GoldenBorderColor : EquippedBorderColor;
		}

		if (playFeedback)
		{
			PlayFeedbackPulse();
		}

		if (_isHovered)
		{
			ShowHoverTip();
		}
		else
		{
			HideHoverTip();
		}
	}

	public void Flash()
	{
		if (IsValid)
		{
			PlayFeedbackPulse();
		}
	}

	private void PlayFeedbackPulse()
	{
		if (!GodotObject.IsInstanceValid(_slotPanel))
		{
			return;
		}
		_feedbackTween?.Kill();
		_slotPanel.Scale = new Vector2(1.24f, 1.24f);
		_slotPanel.Modulate = new Color(1.25f, 1.18f, 0.92f, 1f);
		_feedbackTween = _slotPanel.CreateTween().SetParallel();
		_feedbackTween.TweenProperty(_slotPanel, "scale", Vector2.One, 0.22).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
		_feedbackTween.TweenProperty(_slotPanel, "modulate", Colors.White, 0.22).SetEase(Tween.EaseType.Out);
	}

	private void OnSlotGuiInput(InputEvent inputEvent)
	{
		if (inputEvent is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
		{
			PlayFeedbackPulse();
			ShowHoverTip();
		}
	}

	private void ShowHoverTip()
	{
		try
		{
			if (!IsValid || !Root.Visible || !Root.IsVisibleInTree())
			{
				return;
			}

			TrinketSlotState? equipped = TrinketManager.GetEquippedTrinket(_boundPlayer);
			HoverTip tip;
			if (equipped == null)
			{
				LocString emptyTitle = new LocString("relics", "ISAAC_TRINKET_SLOT.empty_title");
				LocString emptyDesc = new LocString("relics", "ISAAC_TRINKET_SLOT.empty_description");
				Texture2D? emptyIcon = EmbeddedAssetHelper.LoadTexture("trinket_empty_slot.png");
				tip = new HoverTip(emptyTitle, emptyDesc, emptyIcon);
			}
			else
			{
				LocString titleLoc = equipped.Definition.GetTitleLoc();
				LocString descLoc = equipped.Definition.GetDescriptionLoc();
				equipped.Effect.PopulateDescriptionVars(descLoc, _boundPlayer, equipped.RuntimeState);
				string tagKey = equipped.RuntimeState.IsGolden ? "ISAAC_TRINKET_SLOT.golden_tag" : "ISAAC_TRINKET_SLOT.type_tag";
				string tagLabel = new LocString("relics", tagKey).GetFormattedText();
				string fullDesc = $"[gold]{tagLabel}[/gold]\n{descLoc.GetFormattedText()}";
				Texture2D? icon = equipped.Definition.LoadIcon();
				tip = new HoverTip(titleLoc, fullDesc, icon);
			}

			NHoverTipSet.Remove(Root);
			NHoverTipSet? tipSet = NHoverTipSet.CreateAndShow(Root, new IHoverTip[] { tip }, HoverTipAlignment.None);
			tipSet?.SetAlignmentBelow(new Vector2(_slotPanel.GlobalPosition.X, _slotPanel.GlobalPosition.Y + _slotPanel.Size.Y + 6f));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Trinkets] ShowHoverTip failed: {ex.Message}");
		}
	}

	private void HideHoverTip()
	{
		try
		{
			if (GodotObject.IsInstanceValid(Root))
			{
				NHoverTipSet.Remove(Root);
			}
		}
		catch
		{
		}
	}
}
