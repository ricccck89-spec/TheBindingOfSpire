using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// 在顶部栏（血量/魂心/金币一排）显示当前恶魔房与天使房开启概率，使用以撒原版 Found HUD 图标。
/// </summary>
public static class NTopBarDevilAngelPatch
{
	private const string ContainerName = "IsaacDevilAngelChanceBar";

	private static MarginContainer? _rootContainer;
	private static MegaLabel? _devilLabel;
	private static MegaLabel? _angelLabel;
	private static TextureRect? _devilIcon;
	private static TextureRect? _angelIcon;
	private static float _lastDevilRate = -1f;
	private static float _lastAngelRate = -1f;
	private static bool _lastReduced;
	private static int _lastActIndex = -999;

	[HarmonyPatch(typeof(NTopBar), "_Ready")]
	public static class PatchTopBarReady
	{
		public static void Postfix(NTopBar __instance)
		{
			EnsureAttached(__instance);
			Refresh(force: true);
		}
	}

	[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
	public static class PatchTopBarInitialize
	{
		public static void Postfix(NTopBar __instance)
		{
			EnsureAttached(__instance);
			Refresh(force: true);
		}
	}

	private static void EnsureAttached(NTopBar topBar)
	{
		try
		{
			if (topBar == null || !GodotObject.IsInstanceValid(topBar))
			{
				return;
			}

			Node? parent = topBar.Gold?.GetParent() ?? topBar.LeftContainer;
			if (parent == null || !GodotObject.IsInstanceValid(parent))
			{
				return;
			}

			if (parent.HasNode(ContainerName))
			{
				MarginContainer? existing = parent.GetNodeOrNull<MarginContainer>(ContainerName);
				if (existing != null && GodotObject.IsInstanceValid(existing))
				{
					_rootContainer = existing;
					_devilLabel = existing.GetNodeOrNull<MegaLabel>("VBox/DevilRow/DevilLabel");
					_angelLabel = existing.GetNodeOrNull<MegaLabel>("VBox/AngelRow/AngelLabel");
					_devilIcon = existing.GetNodeOrNull<TextureRect>("VBox/DevilRow/DevilIcon");
					_angelIcon = existing.GetNodeOrNull<TextureRect>("VBox/AngelRow/AngelIcon");
					return;
				}
			}

			MarginContainer margin = new MarginContainer
			{
				Name = ContainerName,
				LayoutMode = 2,
				CustomMinimumSize = new Vector2(82f, 80f),
				MouseFilter = Control.MouseFilterEnum.Stop
			};
			margin.AddThemeConstantOverride("margin_left", 8);
			margin.AddThemeConstantOverride("margin_right", 4);
			margin.AddThemeConstantOverride("margin_top", 10);
			margin.AddThemeConstantOverride("margin_bottom", 10);

			VBoxContainer vbox = new VBoxContainer
			{
				Name = "VBox",
				LayoutMode = 2,
				Alignment = BoxContainer.AlignmentMode.Center,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			vbox.AddThemeConstantOverride("separation", 0);
			margin.AddChild(vbox);

			Texture2D? devilTex = EmbeddedAssetHelper.LoadTexture("hud_devil_chance.png");
			Texture2D? angelTex = EmbeddedAssetHelper.LoadTexture("hud_angel_chance.png");
			Font? font = ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres", "Font", ResourceLoader.CacheMode.Reuse);

			HBoxContainer devilRow = new HBoxContainer
			{
				Name = "DevilRow",
				LayoutMode = 2,
				Alignment = BoxContainer.AlignmentMode.Begin,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			devilRow.AddThemeConstantOverride("separation", 4);
			TextureRect devilIcon = CreateIconRect("DevilIcon", devilTex);
			MegaLabel devilLabel = CreateChanceLabel("DevilLabel", new Color(0.96f, 0.34f, 0.38f), font);
			devilRow.AddChild(devilIcon);
			devilRow.AddChild(devilLabel);

			HBoxContainer angelRow = new HBoxContainer
			{
				Name = "AngelRow",
				LayoutMode = 2,
				Alignment = BoxContainer.AlignmentMode.Begin,
				MouseFilter = Control.MouseFilterEnum.Ignore
			};
			angelRow.AddThemeConstantOverride("separation", 4);
			TextureRect angelIcon = CreateIconRect("AngelIcon", angelTex);
			MegaLabel angelLabel = CreateChanceLabel("AngelLabel", new Color(0.98f, 0.90f, 0.56f), font);
			angelRow.AddChild(angelIcon);
			angelRow.AddChild(angelLabel);

			vbox.AddChild(devilRow);
			vbox.AddChild(angelRow);

			margin.MouseEntered += () => ShowHoverTip(margin);
			margin.MouseExited += () => HideHoverTip(margin);
			margin.TreeExiting += () => HideHoverTip(margin);

			// 轻量定时轮询作为换幕/外部变更的兜底刷新（仅数值变化时更新 UI）
			Timer pollTimer = new Timer
			{
				Name = "PollTimer",
				WaitTime = 0.3,
				Autostart = true,
				OneShot = false
			};
			pollTimer.Timeout += () => Refresh(force: false);
			margin.AddChild(pollTimer);

			parent.AddChild(margin, forceReadableName: false, Node.InternalMode.Disabled);
			if (topBar.Gold != null && GodotObject.IsInstanceValid(topBar.Gold) && topBar.Gold.GetParent() == parent)
			{
				int goldIdx = topBar.Gold.GetIndex();
				parent.MoveChild(margin, goldIdx + 1);
			}

			_rootContainer = margin;
			_devilLabel = devilLabel;
			_angelLabel = angelLabel;
			_devilIcon = devilIcon;
			_angelIcon = angelIcon;
			_lastActIndex = -999;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to attach Devil/Angel chance HUD to NTopBar: {ex.Message}");
		}
	}

	private static TextureRect CreateIconRect(string name, Texture2D? tex)
	{
		return new TextureRect
		{
			Name = name,
			Texture = tex,
			CustomMinimumSize = new Vector2(24f, 26f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			LayoutMode = 2,
			SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
	}

	private static MegaLabel CreateChanceLabel(string name, Color color, Font? font)
	{
		MegaLabel label = new MegaLabel
		{
			Name = name,
			CustomMinimumSize = new Vector2(46f, 26f),
			LayoutMode = 2,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Left,
			AutoSizeEnabled = false,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		label.AddThemeColorOverride("font_color", color);
		label.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.25f));
		label.AddThemeColorOverride("font_outline_color", new Color(0.0980392f, 0.160784f, 0.188235f));
		label.AddThemeConstantOverride("shadow_offset_x", 2);
		label.AddThemeConstantOverride("shadow_offset_y", 2);
		label.AddThemeConstantOverride("outline_size", 6);
		label.AddThemeConstantOverride("shadow_outline_size", 0);
		if (font != null)
		{
			label.AddThemeFontOverride("font", font);
		}
		label.AddThemeFontSizeOverride("font_size", 18);
		return label;
	}

	public static void Refresh(bool force = false)
	{
		try
		{
			if (_rootContainer == null || !GodotObject.IsInstanceValid(_rootContainer))
			{
				return;
			}
			if (_devilLabel == null || !GodotObject.IsInstanceValid(_devilLabel)
				|| _angelLabel == null || !GodotObject.IsInstanceValid(_angelLabel))
			{
				return;
			}

			RunState? runState = RunManager.Instance?.DebugOnlyGetState();
			int actIndex = runState?.CurrentActIndex ?? 0;
			float baseDevilRate = IsaacPlugin.modSave?.DevilRoomOpenRate ?? 0f;
			float baseAngelRate = IsaacPlugin.modSave?.AngelRoomOpenRate ?? 0f;
			DevilAngelPoolHelper.GetEffectiveRoomRates(runState, baseDevilRate, baseAngelRate, out float devilRate, out float angelRate);
			bool reduced = IsaacPlugin.modSave?.DevilRateReduced ?? false;

			if (!force
				&& actIndex == _lastActIndex
				&& MathF.Abs(devilRate - _lastDevilRate) < 0.01f
				&& MathF.Abs(angelRate - _lastAngelRate) < 0.01f
				&& reduced == _lastReduced)
			{
				return;
			}

			_lastActIndex = actIndex;
			_lastDevilRate = devilRate;
			_lastAngelRate = angelRate;
			_lastReduced = reduced;

			// 仅 Act 1 (0) 和 Act 2 (1) 的 Boss 战后会判定恶魔房/天使房
			bool activeInCurrentAct = actIndex <= 1;
			_rootContainer.Visible = activeInCurrentAct;
			if (!activeInCurrentAct)
			{
				HideHoverTip(_rootContainer);
				return;
			}

			_devilLabel.SetTextAutoSize(FormatPercent(devilRate));
			_angelLabel.SetTextAutoSize(FormatPercent(angelRate));

			// 概率为 0 时略微降低透明度，视觉更清晰
			if (_devilIcon != null && GodotObject.IsInstanceValid(_devilIcon))
			{
				_devilIcon.Modulate = devilRate > 0.01f ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
			}
			if (_angelIcon != null && GodotObject.IsInstanceValid(_angelIcon))
			{
				_angelIcon.Modulate = angelRate > 0.01f ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
			}
			_devilLabel.Modulate = devilRate > 0.01f ? Colors.White : new Color(1f, 1f, 1f, 0.55f);
			_angelLabel.Modulate = angelRate > 0.01f ? Colors.White : new Color(1f, 1f, 1f, 0.55f);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Refresh Devil/Angel HUD failed: {ex.Message}");
		}
	}

	private static string FormatPercent(float rate)
	{
		float clamped = Math.Clamp(rate, 0f, 100f);
		float rounded = MathF.Round(clamped, 1);
		if (MathF.Abs(rounded - MathF.Round(rounded)) < 0.05f)
		{
			return $"{MathF.Round(rounded):0}%";
		}
		return $"{rounded:0.0}%";
	}

	private static void ShowHoverTip(Control owner)
	{
		try
		{
			if (!GodotObject.IsInstanceValid(owner) || !owner.Visible)
			{
				return;
			}

			RunState? runState = RunManager.Instance?.DebugOnlyGetState();
			float baseDevilRate = IsaacPlugin.modSave?.DevilRoomOpenRate ?? 0f;
			float baseAngelRate = IsaacPlugin.modSave?.AngelRoomOpenRate ?? 0f;
			DevilAngelPoolHelper.GetEffectiveRoomRates(runState, baseDevilRate, baseAngelRate, out float devilRate, out float angelRate);
			bool reduced = IsaacPlugin.modSave?.DevilRateReduced ?? false;
			bool hasDeal = HasMadeDevilDeal();

			LocString titleLoc = new LocString("relics", "DEVIL_ANGEL_HUD.title");
			LocString descLoc = new LocString("relics", "DEVIL_ANGEL_HUD.description");
			LocString dealLoc = new LocString("relics", hasDeal ? "DEVIL_ANGEL_HUD.deal_locked" : "DEVIL_ANGEL_HUD.deal_none");
			LocString dmgLoc = new LocString("relics", reduced ? "DEVIL_ANGEL_HUD.dmg_reduced" : "DEVIL_ANGEL_HUD.dmg_safe");
			descLoc.Add(new StringVar("DevilRate", FormatPercent(devilRate)));
			descLoc.Add(new StringVar("AngelRate", FormatPercent(angelRate)));
			descLoc.Add(new StringVar("DealStatus", dealLoc.GetFormattedText()));
			descLoc.Add(new StringVar("DamageStatus", dmgLoc.GetFormattedText()));

			Texture2D? tipIcon = angelRate > devilRate
				? EmbeddedAssetHelper.LoadTexture("hud_angel_chance.png")
				: EmbeddedAssetHelper.LoadTexture("hud_devil_chance.png");

			HoverTip tip = new HoverTip(titleLoc, descLoc, tipIcon);
			NHoverTipSet.Remove(owner);
			NHoverTipSet? tipSet = NHoverTipSet.CreateAndShow(owner, new IHoverTip[] { tip }, HoverTipAlignment.None);
			tipSet?.SetAlignmentBelow(new Vector2(owner.GlobalPosition.X, owner.GlobalPosition.Y + owner.Size.Y + 8f));
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] ShowHoverTip for Devil/Angel HUD failed: {ex.Message}");
		}
	}

	private static void HideHoverTip(Control owner)
	{
		try
		{
			if (owner != null && GodotObject.IsInstanceValid(owner))
			{
				NHoverTipSet.Remove(owner);
			}
		}
		catch
		{
		}
	}

	private static bool HasMadeDevilDeal()
	{
		try
		{
			if (IsaacPlugin.modSave?.DealWithDevil == null)
			{
				return false;
			}
			return IsaacPlugin.modSave.DealWithDevil.Values.Any((bool v) => v);
		}
		catch
		{
		}
		return false;
	}
}
