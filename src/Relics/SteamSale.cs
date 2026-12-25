using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
		if (Owner?.RunState?.CurrentRoom is MerchantRoom)
		{
			ResetShopState();
			AssignFlashSaleAndRefresh();
		}
		return Task.CompletedTask;
	}

	public override Task BeforeRoomEntered(AbstractRoom room)
	{
		if (Owner?.RunState == null || Owner.RunState.CurrentRoomCount <= 1)
		{
			ResetShopState();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (Owner?.RunState == null || Owner.RunState.CurrentRoomCount > 1)
		{
			return;
		}

		ResetShopState();
		if (room is MerchantRoom)
		{
			AssignFlashSaleAndRefresh();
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
		return Math.Floor(originalPrice * factor);
	}

	private void ResetShopState()
	{
		_purchasesInCurrentShop = 0;
		_freeItemsClaimedInCurrentShop = 0;
		_flashSaleEntryId = null;
	}

	private void AssignFlashSaleAndRefresh()
	{
		MerchantInventory? inventory = GetOwnerInventory();
		if (inventory == null)
		{
			return;
		}

		List<MerchantEntry> candidates = inventory.AllEntries
			.Where(entry => entry.IsStocked && entry.Id.HasValue)
			.ToList();

		if (candidates.Count > 0)
		{
			MerchantEntry picked = candidates[Owner.PlayerRng.Shops.NextInt(candidates.Count)];
			_flashSaleEntryId = picked.Id;
			Flash();
		}

		RefreshOwnerShopPrices(inventory);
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

	private void RefreshOwnerShopPrices(MerchantInventory? inventory = null)
	{
		inventory ??= GetOwnerInventory();
		if (inventory != null)
		{
			foreach (MerchantEntry entry in inventory.AllEntries)
			{
				entry.CalcCost();
				entry.OnMerchantInventoryUpdated();
			}
		}

		if (Owner != null && LocalContext.IsMe(Owner))
		{
			ConsumableManager.RefreshCurrentMerchantPrices();
		}
	}
}
