using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using BindingOfTheSpire.Entities;

namespace BindingOfTheSpire.UI;

/// <summary>
/// Pure C# Devil/Angel Room inventory displaying up to 4 relic pedestals directly on the room floor.
/// </summary>
public sealed class SanctumStockView : NMerchantInventory
{
	private const int MaxSlots = 4;
	private readonly Control _slotsHolder;
	private readonly Control _relicsRoot;
	private readonly SanctumReturnButton _hiddenBack;
	private readonly SanctumPointerHand _hiddenHand;
	private readonly ColorRect _hiddenBackstop;

	public SanctumOfferBoard? SanctumOfferBoard { get; private set; }

	public SanctumStockView()
	{
		Name = "SanctumOfferBoard";
		SetAnchorsPreset(LayoutPreset.FullRect);
		MouseFilter = MouseFilterEnum.Ignore;

		_hiddenBackstop = new ColorRect
		{
			Name = "Backstop",
			Visible = false,
			MouseFilter = MouseFilterEnum.Ignore
		};
		AddChild(_hiddenBackstop);

		_slotsHolder = new Control
		{
			Name = "SlotsContainer",
			MouseFilter = MouseFilterEnum.Ignore
		};
		_slotsHolder.SetAnchorsPreset(LayoutPreset.FullRect);
		AddChild(_slotsHolder);

		_relicsRoot = new Control
		{
			Name = "RelicContainer",
			MouseFilter = MouseFilterEnum.Ignore
		};
		_relicsRoot.SetAnchorsPreset(LayoutPreset.FullRect);
		_slotsHolder.AddChild(_relicsRoot);

		for (int i = 0; i < MaxSlots; i++)
		{
			PactRelicWidget slot = new PactRelicWidget { Name = $"DevilSlot_{i}" };
			_relicsRoot.AddChild(slot);
		}

		_hiddenBack = new SanctumReturnButton();
		AddChild(_hiddenBack);

		_hiddenHand = new SanctumPointerHand();
		AddChild(_hiddenHand);

		// Wire base NMerchantInventory private fields cleanly so STS2 merchant methods never NRE
		AccessTools.Field(typeof(NMerchantInventory), "_relicContainer")?.SetValue(this, _relicsRoot);
		AccessTools.Field(typeof(NMerchantInventory), "_slotsContainer")?.SetValue(this, _slotsHolder);
		AccessTools.Field(typeof(NMerchantInventory), "_backButton")?.SetValue(this, _hiddenBack);
		AccessTools.Field(typeof(NMerchantInventory), "_backstop")?.SetValue(this, _hiddenBackstop);
		AccessTools.PropertySetter(typeof(NMerchantInventory), "MerchantHand")?.Invoke(this, new object[] { _hiddenHand });
	}

	public IEnumerable<PactRelicWidget> GetDevilRelicSlots()
	{
		return _relicsRoot.GetChildren().OfType<PactRelicWidget>();
	}

	protected override void UpdateNavigation() { }

	public void Initialize(SanctumOfferBoard inventory)
	{
		if (SanctumOfferBoard != null)
		{
			throw new InvalidOperationException("Devil/Angel room inventory already initialized.");
		}
		SanctumOfferBoard = inventory;
		AccessTools.PropertySetter(typeof(NMerchantInventory), "Inventory")?.Invoke(this, new object[] { inventory });

		int activeCount = inventory.DevilRelicEntries.Count;
		for (int i = 0; i < _relicsRoot.GetChildCount(); i++)
		{
			PactRelicWidget slot = _relicsRoot.GetChild<PactRelicWidget>(i);
			if (i < activeCount)
			{
				slot.Initialize(this);
				slot.FillSlot(inventory.DevilRelicEntries[i]);
			}
			else
			{
				slot.Visible = false;
				slot.MouseFilter = MouseFilterEnum.Ignore;
			}
		}

		AccessTools.Method(typeof(NMerchantInventory), "SubscribeToEntries", Array.Empty<Type>())
			?.Invoke(this, Array.Empty<object>());

		foreach (PactRelicOffer entry in inventory.DevilRelicEntries)
		{
			entry.PurchaseCompleted += OnPurchaseCompleted;
		}

		foreach (PactRelicWidget slot in GetDevilRelicSlots())
		{
			NMerchantSlot captured = slot;
			captured.FocusEntered += () =>
			{
				AccessTools.Field(typeof(NMerchantInventory), "_lastSlot")?.SetValue(this, captured);
			};
		}

		RunManager.Instance.PlayerChoiceSynchronizer.FastForwardChoiceIds(new List<uint>());
	}

	public void ShowDirectlyInRoom(int styleIndex)
	{
		if (!SaveManager.Instance.SeenFtue("merchant_ftue"))
		{
			SaveManager.Instance.MarkFtueAsComplete("merchant_ftue");
		}
		Visible = true;
		MouseFilter = MouseFilterEnum.Ignore;
		_hiddenBack.Disable();
		_hiddenBack.Visible = false;
		LayoutSlotsForRoomStyle(styleIndex);
		Callable.From(() => LayoutSlotsForRoomStyle(styleIndex)).CallDeferred();
		AccessTools.PropertySetter(typeof(NMerchantInventory), "IsOpen")?.Invoke(this, new object[] { true });
	}

	public void OpenDevil()
	{
		ShowDirectlyInRoom(0);
	}

	private void LayoutSlotsForRoomStyle(int styleIndex)
	{
		if (SanctumOfferBoard == null)
		{
			return;
		}
		Vector2 viewSize = GetViewportRect().Size;
		if (viewSize.X < 100f || viewSize.Y < 100f)
		{
			viewSize = new Vector2(1920f, 1080f);
		}
		int activeCount = Math.Min(_relicsRoot.GetChildCount(), SanctumOfferBoard.DevilRelicEntries.Count);
		Vector2[] coords = activeCount switch
		{
			1 => new[] { new Vector2(0.50f, 0.56f) },
			2 => new[] { new Vector2(0.41f, 0.56f), new Vector2(0.59f, 0.56f) },
			3 => (styleIndex == 1 || styleIndex == 3)
				? new[] { new Vector2(0.37f, 0.52f), new Vector2(0.50f, 0.60f), new Vector2(0.63f, 0.52f) }
				: new[] { new Vector2(0.37f, 0.56f), new Vector2(0.50f, 0.56f), new Vector2(0.63f, 0.56f) },
			_ => styleIndex == 3
				? new[] { new Vector2(0.41f, 0.48f), new Vector2(0.59f, 0.48f), new Vector2(0.41f, 0.67f), new Vector2(0.59f, 0.67f) }
				: new[] { new Vector2(0.32f, 0.56f), new Vector2(0.44f, 0.56f), new Vector2(0.56f, 0.56f), new Vector2(0.68f, 0.56f) }
		};

		for (int i = 0; i < activeCount; i++)
		{
			if (_relicsRoot.GetChild(i) is PactRelicWidget slot)
			{
				slot.AnchorLeft = 0f;
				slot.AnchorRight = 0f;
				slot.AnchorTop = 0f;
				slot.AnchorBottom = 0f;
				Vector2 center = new Vector2(viewSize.X * coords[i].X, viewSize.Y * coords[i].Y);
				slot.Position = center - slot.Size * 0.5f;
			}
		}
	}

	private void OnPurchaseCompleted(PurchaseStatus status, MerchantEntry entry)
	{
		AccessTools.Method(typeof(NMerchantInventory), "OnPurchaseCompleted", new[] { typeof(PurchaseStatus), typeof(MerchantEntry) })
			?.Invoke(this, new object[] { status, entry });

		int activeCount = SanctumOfferBoard?.DevilRelicEntries.Count ?? 0;
		for (int i = 0; i < Math.Min(_relicsRoot.GetChildCount(), activeCount); i++)
		{
			if (_relicsRoot.GetChild(i) is PactRelicWidget slot)
			{
				AccessTools.Method(typeof(PactRelicWidget), "UpdateVisual")?.Invoke(slot, Array.Empty<object>());
			}
		}
	}
}
