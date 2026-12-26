using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class SteamSale : RelicModel
{
	private int _purchasesInCurrentShop;
	private int _freeItemsClaimedInCurrentShop;
	private uint? _flashSaleEntryId;
	private MerchantRoom? _activeShopRoom;
	private bool _ignoreNextSelfPurchase;

	public override RelicRarity Rarity => RelicRarity.Shop;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("BaseDiscount", 35m),
		new IntVar("FlashDiscount", 75m),
		new IntVar("StepDiscount", 15m),
		new IntVar("FreeThreshold", 5m),
		new IntVar("MaxFreeItems", 2m)
	];

	public override Task AfterObtained()
	{
		if (Owner?.RunState?.CurrentRoom is MerchantRoom merchantRoom)
		{
			ResetShopState();
			_activeShopRoom = merchantRoom;
			_ignoreNextSelfPurchase = true;
			AssignFlashSaleAndRefresh(excludeSelfRelic: true);
		}
		return Task.CompletedTask;
	}

	public override Task BeforeRoomEntered(AbstractRoom room)
	{
		if (room is not MerchantRoom || !ReferenceEquals(room, _activeShopRoom))
		{
			ResetShopState();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (room is MerchantRoom merchantRoom)
		{
			if (!ReferenceEquals(merchantRoom, _activeShopRoom))
			{
				ResetShopState();
				_activeShopRoom = merchantRoom;
				AssignFlashSaleAndRefresh(excludeSelfRelic: false);
			}
		}
		else
		{
			ResetShopState();
		}
	}

	public override Task AfterItemPurchased(Player player, MerchantEntry itemPurchased, int goldSpent)
	{
		if (player != Owner
			|| Owner?.RunState?.CurrentRoom is not MerchantRoom
			|| itemPurchased is PactRelicOffer)
		{
			return Task.CompletedTask;
		}

		// Buying SteamSale itself triggers AfterObtained() immediately before AfterItemPurchased().
		// Do not count the self-purchase as item #1 of the progressive discount.
		if (_ignoreNextSelfPurchase && itemPurchased is MerchantRelicEntry)
		{
			_ignoreNextSelfPurchase = false;
			RefreshOwnerShopPrices();
			return Task.CompletedTask;
		}
		_ignoreNextSelfPurchase = false;

		int freeThresholdIndex = DynamicVars["FreeThreshold"].IntValue - 1;
		int maxFreeItems = DynamicVars["MaxFreeItems"].IntValue;
		if (_purchasesInCurrentShop >= freeThresholdIndex && _freeItemsClaimedInCurrentShop < maxFreeItems)
		{
			_freeItemsClaimedInCurrentShop++;
		}

		_purchasesInCurrentShop++;
		RefreshOwnerShopPrices();

		if (_purchasesInCurrentShop == freeThresholdIndex && _freeItemsClaimedInCurrentShop < maxFreeItems)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_CASH_REGISTER, 0.65f);
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal originalPrice)
	{
		if (player != Owner || entry is PactRelicOffer)
		{
			return originalPrice;
		}

		int baseDiscount = DynamicVars["BaseDiscount"].IntValue;
		int stepDiscount = DynamicVars["StepDiscount"].IntValue;
		int freeThresholdIndex = DynamicVars["FreeThreshold"].IntValue - 1;
		int maxFreeItems = DynamicVars["MaxFreeItems"].IntValue;

		// 喜加一免单：第 5 件起 0 元免单（单店限免 2 件），之后保持最高阶 80% 折扣
		if (_purchasesInCurrentShop >= freeThresholdIndex && _freeItemsClaimedInCurrentShop < maxFreeItems)
		{
			return 0m;
		}

		int tierDiscount = Math.Min(80, baseDiscount + _purchasesInCurrentShop * stepDiscount);
		int effectiveDiscount = tierDiscount;

		if (_flashSaleEntryId.HasValue && entry.Id.HasValue && entry.Id.Value == _flashSaleEntryId.Value)
		{
			effectiveDiscount = Math.Max(effectiveDiscount, DynamicVars["FlashDiscount"].IntValue);
		}

		decimal factor = (100m - effectiveDiscount) / 100m;
		return Math.Max(0m, Math.Floor(originalPrice * factor));
	}

	private void ResetShopState()
	{
		_purchasesInCurrentShop = 0;
		_freeItemsClaimedInCurrentShop = 0;
		_flashSaleEntryId = null;
		_activeShopRoom = null;
		_ignoreNextSelfPurchase = false;
	}

	private void AssignFlashSaleAndRefresh(bool excludeSelfRelic)
	{
		MerchantInventory? inventory = GetOwnerInventory();
		if (inventory == null)
		{
			return;
		}

		List<MerchantEntry> candidates = inventory.AllEntries
			.Where(entry => entry.IsStocked
				&& entry.Id.HasValue
				&& entry is not PactRelicOffer
				&& (!excludeSelfRelic || entry is not MerchantRelicEntry relicEntry || !ReferenceEquals(relicEntry.Model, this)))
			.ToList();

		if (candidates.Count > 0)
		{
			MerchantEntry picked = candidates[Owner.PlayerRng.Shops.NextInt(candidates.Count)];
			_flashSaleEntryId = picked.Id;
			Flash();
		}

		RefreshOwnerShopPrices();
	}

	private MerchantInventory? GetOwnerInventory()
	{
		if (Owner == null)
		{
			return null;
		}

		return RunManager.Instance?.MerchantSynchronizer?.GetInventoryFor(Owner)
			?? (LocalContext.IsMe(Owner) ? NMerchantRoom.Instance?.Inventory?.Inventory : null);
	}

	private void RefreshOwnerShopPrices()
	{
		// Never call entry.CalcCost() here: CalcCost() re-rolls base prices with RNG and throws
		// NullReferenceException on sold-out slots (where Model / CreationResult is null).
		// MerchantEntry.Cost dynamically invokes Hook.ModifyMerchantPrice on every read;
		// refreshing UI slot visuals is sufficient and safe.
		if (Owner != null && LocalContext.IsMe(Owner))
		{
			ConsumableManager.RefreshCurrentMerchantPrices();
			Callable.From(ConsumableManager.RefreshCurrentMerchantPrices).CallDeferred();
		}
	}
}
