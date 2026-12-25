using System;
using System.Collections.Generic;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.Fonts;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.addons.mega_text;

namespace BindingOfTheSpire.UI;

/// <summary>
/// 虚空在商店 / 恶魔房右键时弹出的单选吞噬弹窗（仅在点击者本地打开，选定后再广播 VoidConsumeAction）。
/// </summary>
internal static class VoidSelectPopup
{
	internal sealed class OptionItem
	{
		public int SlotIndex { get; init; }
		public RelicModel Relic { get; init; } = null!;
		public int Cost { get; init; }
		public bool CanAfford { get; init; }
	}

	private static CanvasLayer? _activeLayer;

	public static bool IsOpen => _activeLayer != null && GodotObject.IsInstanceValid(_activeLayer);

	public static void CloseActive()
	{
		try
		{
			if (_activeLayer != null && GodotObject.IsInstanceValid(_activeLayer))
			{
				_activeLayer.QueueFree();
			}
		}
		catch
		{
		}
		finally
		{
			_activeLayer = null;
		}
	}

	public static void Show(
		bool isDevilRoom,
		List<OptionItem> options,
		Action<OptionItem> onSelected,
		Action? onCancelled = null)
	{
		CloseActive();

		Node? host = NGame.Instance;
		if (host == null || !GodotObject.IsInstanceValid(host))
		{
			onCancelled?.Invoke();
			return;
		}

		try
		{
			bool isZhs = IsChineseLanguage();
			CanvasLayer layer = new CanvasLayer
			{
				Name = "IsaacVoidSelectLayer",
				Layer = 95
			};

			// 全屏半透明遮罩（点击空白处可取消）
			ColorRect backdrop = new ColorRect
			{
				Name = "Backdrop",
				Color = new Color(0.03f, 0.02f, 0.06f, 0.72f),
				MouseFilter = Control.MouseFilterEnum.Stop
			};
			backdrop.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			layer.AddChild(backdrop);

			CenterContainer center = new CenterContainer
			{
				Name = "Center",
				MouseFilter = Control.MouseFilterEnum.Pass
			};
			center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			backdrop.AddChild(center);

			PanelContainer panel = new PanelContainer
			{
				Name = "Panel",
				MouseFilter = Control.MouseFilterEnum.Stop
			};
			StyleBoxFlat panelStyle = new StyleBoxFlat
			{
				BgColor = new Color(0.09f, 0.07f, 0.14f, 0.96f),
				BorderColor = new Color(0.58f, 0.35f, 0.85f, 0.92f),
				CornerRadiusTopLeft = 16,
				CornerRadiusTopRight = 16,
				CornerRadiusBottomLeft = 16,
				CornerRadiusBottomRight = 16,
				ContentMarginLeft = 32,
				ContentMarginRight = 32,
				ContentMarginTop = 26,
				ContentMarginBottom = 26
			};
			panelStyle.SetBorderWidthAll(3);
			panel.AddThemeStyleboxOverride("panel", panelStyle);
			center.AddChild(panel);

			VBoxContainer rootVBox = new VBoxContainer
			{
				Alignment = BoxContainer.AlignmentMode.Center
			};
			rootVBox.AddThemeConstantOverride("separation", 22);
			panel.AddChild(rootVBox);

			Label titleLabel = new Label
			{
				Text = isZhs
					? (isDevilRoom ? "虚空：选择 1 件恶魔遗物吞噬（扣除最大生命）" : "虚空：选择 1 件商店遗物吞噬（扣除金币）")
					: (isDevilRoom ? "Void: Choose 1 Devil Relic to Consume (Costs Max HP)" : "Void: Choose 1 Shop Relic to Consume (Costs Gold)"),
				HorizontalAlignment = HorizontalAlignment.Center
			};
			ApplyFont(titleLabel, 28, new Color(0.95f, 0.90f, 1.0f));
			rootVBox.AddChild(titleLabel);

			HBoxContainer cardsRow = new HBoxContainer
			{
				Alignment = BoxContainer.AlignmentMode.Center
			};
			cardsRow.AddThemeConstantOverride("separation", 18);
			rootVBox.AddChild(cardsRow);

			void CancelAndClose()
			{
				CloseActive();
				onCancelled?.Invoke();
			}

			foreach (OptionItem item in options)
			{
				PanelContainer card = CreateOptionCard(item, isDevilRoom, isZhs, () =>
				{
					CloseActive();
					onSelected(item);
				});
				cardsRow.AddChild(card);
			}

			Button cancelBtn = new Button
			{
				Text = isZhs ? "取消（不消耗充能）" : "Cancel (Keep Charge)",
				CustomMinimumSize = new Vector2(220f, 46f),
				SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter
			};
			StyleBoxFlat cancelNormal = new StyleBoxFlat
			{
				BgColor = new Color(0.20f, 0.16f, 0.28f, 0.95f),
				BorderColor = new Color(0.55f, 0.45f, 0.72f, 0.8f),
				CornerRadiusTopLeft = 10,
				CornerRadiusTopRight = 10,
				CornerRadiusBottomLeft = 10,
				CornerRadiusBottomRight = 10
			};
			cancelNormal.SetBorderWidthAll(2);
			StyleBoxFlat cancelHover = (StyleBoxFlat)cancelNormal.Duplicate();
			cancelHover.BgColor = new Color(0.32f, 0.24f, 0.45f, 1.0f);
			cancelBtn.AddThemeStyleboxOverride("normal", cancelNormal);
			cancelBtn.AddThemeStyleboxOverride("hover", cancelHover);
			cancelBtn.AddThemeStyleboxOverride("pressed", cancelHover);
			ApplyFont(cancelBtn, 20, Colors.White);
			cancelBtn.Pressed += CancelAndClose;
			rootVBox.AddChild(cancelBtn);

			backdrop.GuiInput += (InputEvent ev) =>
			{
				if (ev is InputEventMouseButton mb && mb.Pressed && (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right))
				{
					CancelAndClose();
				}
				else if (ev is InputEventKey key && key.Pressed && key.Keycode == Key.Escape)
				{
					CancelAndClose();
				}
			};

			_activeLayer = layer;
			host.AddChild(layer);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to open VoidSelectPopup: {ex.Message}");
			CloseActive();
			onCancelled?.Invoke();
		}
	}

	private static PanelContainer CreateOptionCard(OptionItem item, bool isDevilRoom, bool isZhs, Action onClick)
	{
		PanelContainer card = new PanelContainer
		{
			CustomMinimumSize = new Vector2(180f, 220f),
			MouseFilter = Control.MouseFilterEnum.Stop
		};

		StyleBoxFlat normalStyle = new StyleBoxFlat
		{
			BgColor = item.CanAfford ? new Color(0.14f, 0.11f, 0.22f, 0.96f) : new Color(0.10f, 0.09f, 0.12f, 0.75f),
			BorderColor = item.CanAfford ? new Color(0.45f, 0.35f, 0.65f, 0.85f) : new Color(0.30f, 0.25f, 0.32f, 0.5f),
			CornerRadiusTopLeft = 12,
			CornerRadiusTopRight = 12,
			CornerRadiusBottomLeft = 12,
			CornerRadiusBottomRight = 12,
			ContentMarginLeft = 14,
			ContentMarginRight = 14,
			ContentMarginTop = 14,
			ContentMarginBottom = 14
		};
		normalStyle.SetBorderWidthAll(2);

		StyleBoxFlat hoverStyle = (StyleBoxFlat)normalStyle.Duplicate();
		hoverStyle.BgColor = new Color(0.24f, 0.16f, 0.38f, 1.0f);
		hoverStyle.BorderColor = new Color(0.85f, 0.65f, 1.0f, 1.0f);

		card.AddThemeStyleboxOverride("panel", normalStyle);
		if (!item.CanAfford)
		{
			card.Modulate = new Color(0.75f, 0.75f, 0.75f, 0.65f);
		}

		VBoxContainer vbox = new VBoxContainer
		{
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		vbox.AddThemeConstantOverride("separation", 10);
		card.AddChild(vbox);

		TextureRect iconRect = new TextureRect
		{
			Texture = item.Relic.Icon,
			CustomMinimumSize = new Vector2(96f, 96f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		vbox.AddChild(iconRect);

		Label nameLabel = new Label
		{
			Text = item.Relic.Title.GetFormattedText(),
			HorizontalAlignment = HorizontalAlignment.Center,
			AutowrapMode = TextServer.AutowrapMode.WordSmart,
			CustomMinimumSize = new Vector2(150f, 0f),
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		ApplyFont(nameLabel, 20, Colors.White);
		vbox.AddChild(nameLabel);

		string costText;
		if (isDevilRoom)
		{
			costText = isZhs ? $"-{item.Cost} 最大生命" : $"-{item.Cost} Max HP";
		}
		else
		{
			costText = isZhs ? $"{item.Cost} 金币" : $"{item.Cost} Gold";
		}
		Color costColor = !item.CanAfford
			? new Color(0.95f, 0.30f, 0.30f)
			: (isDevilRoom ? new Color(1.0f, 0.42f, 0.45f) : new Color(1.0f, 0.85f, 0.35f));

		Label costLabel = new Label
		{
			Text = costText,
			HorizontalAlignment = HorizontalAlignment.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		ApplyFont(costLabel, 20, costColor);
		vbox.AddChild(costLabel);

		card.MouseEntered += () =>
		{
			if (item.CanAfford)
			{
				card.AddThemeStyleboxOverride("panel", hoverStyle);
			}
			try
			{
				NHoverTipSet.CreateAndShow(card, item.Relic.HoverTips).SetAlignment(card, HoverTipAlignment.Right);
			}
			catch
			{
			}
		};
		card.MouseExited += () =>
		{
			card.AddThemeStyleboxOverride("panel", normalStyle);
			try
			{
				NHoverTipSet.Remove(card);
			}
			catch
			{
			}
		};
		card.TreeExiting += () =>
		{
			try
			{
				NHoverTipSet.Remove(card);
			}
			catch
			{
			}
		};

		if (item.CanAfford)
		{
			card.GuiInput += (InputEvent ev) =>
			{
				if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
				{
					try { NHoverTipSet.Remove(card); } catch { }
					onClick();
				}
			};
		}

		return card;
	}

	private static void ApplyFont(Control ctrl, int fontSize, Color color)
	{
		ctrl.AddThemeFontSizeOverride("font_size", fontSize);
		ctrl.AddThemeColorOverride("font_color", color);
		try
		{
			Font? font = ResourceLoader.Load<Font>("res://fonts/kreon_regular.ttf", "Font", ResourceLoader.CacheMode.Reuse);
			if (font != null)
			{
				ctrl.AddThemeFontOverride("font", font);
			}
			ctrl.ApplyLocaleFontSubstitution(FontType.Regular, ThemeConstants.Label.Font);
		}
		catch
		{
		}
	}

	private static bool IsChineseLanguage()
	{
		try
		{
			string? lang = LocManager.Instance?.Language;
			return string.IsNullOrEmpty(lang) || lang.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
		}
		catch
		{
			return true;
		}
	}
}
