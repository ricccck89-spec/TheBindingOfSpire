using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using BindingOfTheSpire.Entities;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Devil/Angel Room relic pedestal slot built without .tscn dependencies.
/// </summary>
public sealed class PactRelicWidget : NMerchantSlot
{
	private PactRelicOffer? _relicEntry;
	private RelicModel? _relic;
	private NRelic? _relicNode;
	private Vector2 _relicNodePosition;

	private readonly Control _relicHolder;
	private readonly HBoxContainer _costBox;
	private readonly TextureRect _heartIcon;
	private readonly PactPriceLabel _priceLabel;
	private readonly InteractBoundsControl _hitboxControl;
	private TextureRect? _pedestalRect;

	public override MerchantEntry Entry => _relicEntry!;
	protected override CanvasItem Visual => _relicHolder;

	public PactRelicWidget()
	{
		Name = "DevilRelicSlot";
		CustomMinimumSize = new Vector2(160f, 200f);
		Size = CustomMinimumSize;
		PivotOffset = Size * 0.5f;
		MouseFilter = MouseFilterEnum.Ignore;

		_relicHolder = new Control
		{
			Name = "RelicHolder",
			Position = new Vector2(16f, 8f),
			Size = new Vector2(128f, 128f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_relicHolder);

		_costBox = new HBoxContainer
		{
			Name = "Cost",
			Position = new Vector2(26f, 140f),
			Size = new Vector2(108f, 44f),
			Alignment = BoxContainer.AlignmentMode.Center,
			MouseFilter = MouseFilterEnum.Ignore
		};
		_costBox.AddThemeConstantOverride("separation", 6);
		AddChild(_costBox);

		_heartIcon = new TextureRect
		{
			Name = "HeartIcon",
			TextureFilter = TextureFilterEnum.Nearest,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			CustomMinimumSize = new Vector2(40f, 34f),
			MouseFilter = MouseFilterEnum.Ignore
		};
		if (ResourceLoader.Exists("res://BindingOfTheSpire/ui/heart.png"))
		{
			_heartIcon.Texture = ResourceLoader.Load<Texture2D>("res://BindingOfTheSpire/ui/heart.png");
		}
		_costBox.AddChild(_heartIcon);

		_priceLabel = new PactPriceLabel
		{
			Name = "CostLabel"
		};
		_costBox.AddChild(_priceLabel);
		_priceLabel.Owner = this;
		_priceLabel.UniqueNameInOwner = true;

		_hitboxControl = new InteractBoundsControl
		{
			Name = "Hitbox",
			Position = new Vector2(16f, 8f),
			Size = new Vector2(128f, 128f)
		};
		AddChild(_hitboxControl);
		_hitboxControl.Owner = this;
		_hitboxControl.UniqueNameInOwner = true;

		AccessTools.Field(typeof(NMerchantSlot), "_hitbox")?.SetValue(this, _hitboxControl);
		AccessTools.Field(typeof(NMerchantSlot), "_costLabel")?.SetValue(this, _priceLabel);

		Ready += OnSlotReady;
		TreeExiting += OnSlotExiting;
	}

	private void OnSlotReady()
	{
		ConnectSignals();
	}

	private void OnSlotExiting()
	{
		if (_relicEntry != null)
		{
			_relicEntry.EntryUpdated -= UpdateVisual;
			_relicEntry.PurchaseFailed -= OnDealFailed;
			_relicEntry.PurchaseCompleted -= OnSuccessfulPurchase;
		}
	}

	protected override void CreateHoverTip()
	{
		if (_relicNode?.Model == null)
		{
			return;
		}
		NHoverTipSet tipSet = NHoverTipSet.CreateAndShow(this, _relicNode.Model.HoverTips);
		tipSet.GlobalPosition = GlobalPosition;
		if (GlobalPosition.X > GetViewport().GetVisibleRect().Size.X * 0.5f)
		{
			tipSet.SetAlignment(this, HoverTipAlignment.Left);
			tipSet.GlobalPosition -= Size * 0.5f * Scale;
		}
		else
		{
			tipSet.SetAlignment(this, HoverTipAlignment.Right);
			tipSet.GlobalPosition += Vector2.Right * Size.X * 0.5f * Scale + Vector2.Up * Size.Y * 0.5f * Scale;
		}
	}

	public void FillSlot(PactRelicOffer relicEntry)
	{
		_relicEntry = relicEntry;
		_relic = relicEntry.Model;

		if (relicEntry is AngelRelicEntry && _pedestalRect == null && ResourceLoader.Exists("res://BindingOfTheSpire/ui/angel_pedestal.png"))
		{
			_pedestalRect = new TextureRect
			{
				Name = "AngelPedestal",
				Texture = ResourceLoader.Load<Texture2D>("res://BindingOfTheSpire/ui/angel_pedestal.png"),
				TextureFilter = TextureFilterEnum.Nearest,
				ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
				StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
				MouseFilter = MouseFilterEnum.Ignore,
				Size = new Vector2(128f, 96f),
				Position = new Vector2(16f, 88f)
			};
			AddChild(_pedestalRect);
			MoveChild(_pedestalRect, 0);
		}

		relicEntry.EntryUpdated += UpdateVisual;
		relicEntry.PurchaseFailed += OnDealFailed;
		relicEntry.PurchaseCompleted += OnSuccessfulPurchase;
		UpdateVisual();
	}

	private void OnDealFailed(PurchaseStatus status)
	{
		if (status == PurchaseStatus.Success)
		{
			return;
		}
		float? origX = (float?)AccessTools.Field(typeof(NMerchantSlot), "_originalVisualPosition")?.GetValue(this);
		if (!origX.HasValue)
		{
			origX = _relicHolder.Position.X;
			AccessTools.Field(typeof(NMerchantSlot), "_originalVisualPosition")?.SetValue(this, origX);
		}
		(AccessTools.Field(typeof(NMerchantSlot), "_purchaseFailedTween")?.GetValue(this) as Tween)?.Kill();
		Tween tween = CreateTween();
		tween.TweenMethod(Callable.From<float>(AnimateShake), 0f, 2f, 0.4)
			.SetEase(Tween.EaseType.Out)
			.SetTrans(Tween.TransitionType.Quad);
		AccessTools.Field(typeof(NMerchantSlot), "_purchaseFailedTween")?.SetValue(this, tween);
	}

	private void AnimateShake(float progress)
	{
		float baseX = (float?)AccessTools.Field(typeof(NMerchantSlot), "_originalVisualPosition")?.GetValue(this) ?? 16f;
		Vector2 pos = _relicHolder.Position;
		pos.X = baseX + MathF.Sin(progress * MathF.PI * 2f) * 10f;
		_relicHolder.Position = pos;
	}

	private void OnSuccessfulPurchase(PurchaseStatus _, MerchantEntry __)
	{
		Vector2 startPos = _relicNode?.Icon.GlobalPosition ?? _relicNodePosition;
		if (_relic != null)
		{
			NRun.Instance?.GlobalUi.RelicInventory.AnimateRelic(_relic, startPos);
		}
		UpdateVisual();
		_relic = _relicEntry?.Model;
	}

	protected override void UpdateVisual()
	{
		if (_relicEntry == null)
		{
			return;
		}
		base.UpdateVisual();
		bool isFreeAngel = _relicEntry is AngelRelicEntry;

		if (_relicEntry.Model == null)
		{
			Visible = isFreeAngel;
			MouseFilter = MouseFilterEnum.Ignore;
			_relicHolder.Visible = false;
			_costBox.Visible = false;
			_hitboxControl.Visible = false;
			_hitboxControl.MouseFilter = MouseFilterEnum.Ignore;
			if (_relicNode != null)
			{
				_relicNode.QueueFreeSafely();
				_relicNode = null;
			}
			ClearHoverTip();
			return;
		}

		Visible = true;
		_relicHolder.Visible = true;
		_costBox.Visible = !isFreeAngel;
		_hitboxControl.Visible = true;
		_hitboxControl.MouseFilter = MouseFilterEnum.Stop;

		if (_relicNode != null && _relicNode.Model != _relicEntry.Model)
		{
			_relicNode.QueueFreeSafely();
			_relicNode = null;
		}

		if (_relicNode == null)
		{
			_relicNode = NRelic.Create(_relicEntry.Model, NRelic.IconSize.Large);
			_relicNode.Size = new Vector2(128f, 128f);
			_relicHolder.AddChildSafely(_relicNode);
			_hitboxControl.Position = _relicHolder.Position;
			_hitboxControl.Size = new Vector2(128f, 128f);
		}

		_relic = _relicEntry.Model;
		_relicNodePosition = _relicNode.Icon.GlobalPosition;
		if (!isFreeAngel)
		{
			_priceLabel.SetTextAutoSize(_relicEntry.Cost.ToString());
			_priceLabel.Modulate = _relicEntry.CanAffordPact ? StsColors.cream : StsColors.red;
		}
	}

	protected override void OnPreview()
	{
		ClearHoverTip();
		if (_relicNode?.Model == null)
		{
			return;
		}
		List<RelicModel> list = new List<RelicModel>(1);
		CollectionsMarshal.SetCount(list, 1);
		CollectionsMarshal.AsSpan(list)[0] = _relicNode.Model;
		NGame.Instance.GetInspectRelicScreen().Open(list, _relicNode.Model);
	}
}
