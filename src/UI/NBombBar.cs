using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.addons.mega_text;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Vanilla-styled TopBar bomb counter placed directly to the left of Gold.
/// Reuses the classic gray skull bomb sprite (0,0,32,32) from vfx_isaac_bomb.png.
/// </summary>
public sealed class NBombBar
{
	public const string ContainerName = "IsaacBombBar";

	private static readonly Color BombTextColor = new Color(0.82f, 0.84f, 0.88f);

	public MarginContainer Root { get; }

	private readonly TextureRect _iconRect;
	private readonly MegaLabel _countLabel;
	private Tween? _feedbackTween;
	private Player? _boundPlayer;
	private bool _isHovered;
	private bool _throwing;

	public bool IsValid => GodotObject.IsInstanceValid(Root) && GodotObject.IsInstanceValid(_iconRect) && GodotObject.IsInstanceValid(_countLabel);

	public NBombBar()
	{
		Root = new MarginContainer
		{
			Name = ContainerName,
			LayoutMode = 2,
			MouseFilter = Control.MouseFilterEnum.Stop
		};
		Root.AddThemeConstantOverride("margin_left", 6);
		Root.AddThemeConstantOverride("margin_right", 10);

		HBoxContainer hbox = new HBoxContainer
		{
			Name = "HBox",
			LayoutMode = 2,
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		hbox.AddThemeConstantOverride("separation", 6);
		Root.AddChild(hbox);

		_iconRect = new TextureRect
		{
			Name = "BombIcon",
			CustomMinimumSize = new Vector2(44f, 80f),
			PivotOffset = new Vector2(22f, 40f),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
			LayoutMode = 2,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_iconRect.Texture = BombVisualHelper.GetClassicBombIcon();
		hbox.AddChild(_iconRect);

		Font? font = ResourceLoader.Load<Font>("res://themes/kreon_bold_glyph_space_two.tres", "Font", ResourceLoader.CacheMode.Reuse);
		_countLabel = new MegaLabel
		{
			Name = "BombCount",
			CustomMinimumSize = new Vector2(36f, 80f),
			LayoutMode = 2,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Left,
			AutoSizeEnabled = false,
			MouseFilter = Control.MouseFilterEnum.Ignore
		};
		_countLabel.AddThemeColorOverride("font_color", BombTextColor);
		_countLabel.AddThemeColorOverride("font_shadow_color", new Color(0f, 0f, 0f, 0.25f));
		_countLabel.AddThemeColorOverride("font_outline_color", new Color(0.0980392f, 0.160784f, 0.188235f));
		_countLabel.AddThemeConstantOverride("shadow_offset_x", 4);
		_countLabel.AddThemeConstantOverride("shadow_offset_y", 3);
		_countLabel.AddThemeConstantOverride("outline_size", 10);
		_countLabel.AddThemeConstantOverride("shadow_outline_size", 0);
		if (font != null)
		{
			_countLabel.AddThemeFontOverride("font", font);
		}
		_countLabel.AddThemeFontSizeOverride("font_size", 28);
		hbox.AddChild(_countLabel);

		Root.MouseEntered += OnMouseEntered;
		Root.MouseExited += OnMouseExited;
		Root.GuiInput += OnGuiInput;
	}

	public void Refresh(Player? player, bool playFeedback = false)
	{
		if (!IsValid)
		{
			return;
		}
		_boundPlayer = player;
		if (_iconRect.Texture == null)
		{
			_iconRect.Texture = BombVisualHelper.GetClassicBombIcon();
		}
		int count = player != null ? BombCmd.GetBombs(player) : 0;
		bool canBlood = count <= 0 && BombCmd.CanUseBloodBomb(player);
		_countLabel.SetTextAutoSize(count.ToString());
		// Top-bar bomb HUD always stays the classic gray bomb icon (only fades when 0 bombs and unusable)
		_iconRect.Modulate = (count > 0 || canBlood) ? Colors.White : new Color(1f, 1f, 1f, 0.45f);
		_countLabel.Modulate = (count > 0 || canBlood) ? Colors.White : new Color(1f, 1f, 1f, 0.55f);

		if (playFeedback)
		{
			Flash();
		}
		if (_isHovered)
		{
			ShowHoverTip();
		}
	}

	public void Flash()
	{
		if (!IsValid)
		{
			return;
		}
		_feedbackTween?.Kill();
		_iconRect.Scale = new Vector2(1.24f, 1.24f);
		_feedbackTween = _iconRect.CreateTween();
		_feedbackTween.TweenProperty(_iconRect, "scale", Vector2.One, 0.18f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
	}

	private void OnMouseEntered()
	{
		_isHovered = true;
		ShowHoverTip();
	}

	private void OnMouseExited()
	{
		_isHovered = false;
		if (IsValid)
		{
			NHoverTipSet.Remove(Root);
		}
	}

	private void OnGuiInput(InputEvent @event)
	{
		if (_throwing || _boundPlayer == null)
		{
			return;
		}
		if (@event is InputEventMouseButton mb && mb.Pressed && (mb.ButtonIndex == MouseButton.Left || mb.ButtonIndex == MouseButton.Right))
		{
			if (!BombCmd.CanUseBomb(_boundPlayer))
			{
				return;
			}
			var sync = RunManager.Instance?.ActionQueueSynchronizer;
			if (sync != null)
			{
				sync.RequestEnqueue(new UseBombAction(_boundPlayer));
			}
			else
			{
				_throwing = true;
				_ = ThrowAsync(_boundPlayer);
			}
		}
	}

	private async Task ThrowAsync(Player player)
	{
		try
		{
			await BombCmd.UseBombAsync(player);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Bombs] Failed to place bomb: {ex.Message}");
		}
		finally
		{
			_throwing = false;
		}
	}

	private void ShowHoverTip()
	{
		if (!IsValid)
		{
			return;
		}
		int dmg = BombCmd.GetBombDamage(_boundPlayer!);
		BombVisualHelper.BombModifiers m = BombVisualHelper.GetAllModifiers(_boundPlayer);
		List<string> extras = new List<string>();
		if (m.Hot) extras.Add("热炸弹：+3 燃烧");
		if (m.BobsCurse) extras.Add("鲍勃的诅咒：+5 中毒");
		if (m.Fast) extras.Add("快速炸弹：+6 伤害，引信加快");
		if (m.MrMega) extras.Add("大炸弹：伤害 ×1.5，爆炸扩大");
		if (m.Bobby) extras.Add("博比炸弹：追踪最低生命敌人 +8 伤害");
		if (m.Butt) extras.Add("屁炸弹：释放毒屁，+2 虚弱 / +2 易伤");
		if (m.Sad) extras.Add("悲伤炸弹：环状泪弹 +6 群体伤害");
		if (m.BomberBoy) extras.Add("炸弹小子：十字爆破 +8 伤害");
		if (m.Scatter) extras.Add("分裂炸弹：分裂小炸弹 +6 群体伤害");
		if (m.Sticky) extras.Add("粘性炸弹：粘附最高生命敌人 +2 虚弱/+6 伤害");
		if (m.Rocket) extras.Add("瓶装火箭：火箭直击 +12 伤害");
		if (m.Blood) extras.Add($"血炸弹：炸弹为0时耗 {BombCmd.BloodBombHpCost} HP 投掷，回复 3 HP");
		if (m.Brimstone) extras.Add("硫磺火炸弹：十字硫磺火 +10 群体伤害");
		if (m.Ghost) extras.Add("幽灵炸弹：召唤幽灵 +6 伤害/+2 虚弱");
		if (m.Glitter) extras.Add("闪光炸弹：附带随机掉落");
		if (m.Nancy) extras.Add("南希炸弹：每次随机附加 2 种炸弹效果");
		if (m.Pyromaniac) extras.Add($"纵火狂：回复 {BombCmd.PyromaniacHeal} 生命");
		if (m.HostHat) extras.Add("宿主帽：免疫自爆并获得格挡");
		if (m.Bogo) extras.Add("买一送一炸弹：获得炸弹数量翻倍");

		string extraText = extras.Count > 0 ? "\n" + string.Join("\n", extras) : "";
		string desc = $"战斗中点击放置到敌人面前，引爆后对所有敌人造成 [blue]{dmg}[/blue] 点伤害。{extraText}";

		LocString titleLoc = new LocString("relics", "ISAAC_BOMB_HUD.title");
		HoverTip tip = new HoverTip(titleLoc, desc, _iconRect.Texture);

		NHoverTipSet.Remove(Root);
		NHoverTipSet? tipSet = NHoverTipSet.CreateAndShow(Root, new IHoverTip[] { tip }, HoverTipAlignment.None);
		tipSet?.SetAlignmentBelow(new Vector2(Root.GlobalPosition.X, Root.GlobalPosition.Y + Root.Size.Y + 8f));
	}
}
