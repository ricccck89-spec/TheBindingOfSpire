using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.PotionPools;
using MegaCrit.Sts2.Core.Models.RelicPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Chaos : RelicModel
{
	internal const int ChaosWarpChancePercent = 35;

	private static readonly HashSet<ModelId> ExcludedRelicIds =
	[
		ModelDb.GetId<RKey>(),
		ModelDb.GetId<DeathCertificate>(),
		ModelDb.GetId<KeepersGift>(),
		ModelDb.GetId<Chaos>(),
		ModelDb.GetId<MagicSkin>(),
		ModelDb.GetId<AlabasterBox>(),
		ModelDb.GetId<Circlet>(),
		ModelDb.GetId<FakeMerchantsRug>()
	];

	private uint? _chaosHalfPriceEntryId;

	public override RelicRarity Rarity => RelicRarity.Shop;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("WarpChance", ChaosWarpChancePercent),
		new IntVar("RoomSurpriseChance", 50m),
		new IntVar("FlashDiscount", 50m),
		new IntVar("TreasureGold", 50m),
		new IntVar("FallbackSoulHearts", 10m)
	];

	public override async Task AfterObtained()
	{
		if (Owner == null)
		{
			return;
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.70f);

		// 1. 拾起立刻获得 1 张跨职业升级牌
		await GrantCrossClassUpgradedCardAsync(Owner, Owner.PlayerRng.Rewards);

		// 2. 重铸/赠送 1 瓶稀有药水
		await GrantOrReforgeRarePotionAsync(Owner, Owner.PlayerRng.Rewards, allowReforgeIfFull: true);
	}

	public override Task BeforeRoomEntered(AbstractRoom room)
	{
		if (Owner?.RunState == null || Owner.RunState.CurrentRoomCount <= 1)
		{
			_chaosHalfPriceEntryId = null;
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

		_chaosHalfPriceEntryId = null;

		if (room is MerchantRoom)
		{
			if (Owner.PlayerRng.Rewards.NextInt(0, 100) < DynamicVars["RoomSurpriseChance"].IntValue)
			{
				TryApplyChaosShopFlashDeal();
			}
		}
		else if (room is TreasureRoom)
		{
			if (Owner.PlayerRng.Rewards.NextInt(0, 100) < DynamicVars["RoomSurpriseChance"].IntValue)
			{
				await TriggerTreasureChaosSurpriseAsync();
			}
		}
	}

	public override decimal ModifyMerchantPrice(Player player, MerchantEntry entry, decimal originalPrice)
	{
		if (player != Owner
			|| !_chaosHalfPriceEntryId.HasValue
			|| !entry.Id.HasValue
			|| entry.Id.Value != _chaosHalfPriceEntryId.Value
			|| entry is PactRelicOffer)
		{
			return originalPrice;
		}

		decimal factor = (100m - DynamicVars["FlashDiscount"].BaseValue) / 100m;
		return Math.Floor(originalPrice * factor);
	}

	/// <summary>
	/// 安全白名单跨池抽选：仅从常规(Shared+本职业 Common/Uncommon/Rare/Shop) + 天使池 + 恶魔池 + 星象池中挑选未持有遗物，
	/// 严格排除 Starter、Ancient、剧情神器与不兼容遗物，且严格使用持有者自己的 PlayerRng.Rewards。
	/// </summary>
	internal static RelicModel? PickSafeChaosRelic(Player player, Func<RelicModel, bool>? filter = null)
	{
		if (player?.RunState == null)
		{
			return null;
		}

		HashSet<ModelId> ownedIds = new(player.Relics.Select(relic => relic.Id));
		HashSet<ModelId> seenIds = [];
		List<RelicModel> candidates = [];

		void TryAddCandidate(RelicModel? candidate)
		{
			if (candidate == null)
			{
				return;
			}
			if (!seenIds.Add(candidate.Id))
			{
				return;
			}
			if (ownedIds.Contains(candidate.Id) || ExcludedRelicIds.Contains(candidate.Id))
			{
				return;
			}
			if (candidate.Rarity is RelicRarity.None or RelicRarity.Starter or RelicRarity.Ancient)
			{
				return;
			}
			if (!candidate.IsAllowed(player.RunState))
			{
				return;
			}
			if (filter != null && !filter(candidate))
			{
				return;
			}
			candidates.Add(candidate);
		}

		// 1. 共享池 + 持有者职业池的常规/商店遗物
		foreach (RelicModel relic in ModelDb.RelicPool<SharedRelicPool>().AllRelics)
		{
			if (relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare or RelicRarity.Shop)
			{
				TryAddCandidate(relic);
			}
		}

		if (player.Character?.RelicPool != null)
		{
			foreach (RelicModel relic in player.Character.RelicPool.AllRelics)
			{
				if (relic.Rarity is RelicRarity.Common or RelicRarity.Uncommon or RelicRarity.Rare or RelicRarity.Shop)
				{
					TryAddCandidate(relic);
				}
			}
		}

		// 2. 天使池 + 恶魔池 + 星象池
		foreach (ModelId id in IsaacPlugin.BuildAngelPoolSnapshot())
		{
			TryAddCandidate(ModelDb.GetByIdOrNull<RelicModel>(id));
		}
		foreach (ModelId id in IsaacPlugin.BuildDevilPoolSnapshot())
		{
			TryAddCandidate(ModelDb.GetByIdOrNull<RelicModel>(id));
		}
		foreach (ModelId id in IsaacPlanetarium.GetAllPlanetariumRelics())
		{
			TryAddCandidate(ModelDb.GetByIdOrNull<RelicModel>(id));
		}

		if (candidates.Count == 0)
		{
			return null;
		}

		RelicModel picked = candidates[player.PlayerRng.Rewards.NextInt(candidates.Count)];
		player.RelicGrabBag.Remove(picked);
		return picked;
	}

	private void TryApplyChaosShopFlashDeal()
	{
		MerchantInventory? inventory = RunManager.Instance?.MerchantSynchronizer?.GetInventoryFor(Owner)
			?? (LocalContext.IsMe(Owner) ? NMerchantRoom.Instance?.Inventory?.Inventory : null);
		if (inventory == null)
		{
			return;
		}

		List<MerchantRelicEntry> stockedRelics = inventory.RelicEntries
			.Where(entry => entry.IsStocked && entry.Id.HasValue)
			.ToList();
		if (stockedRelics.Count == 0)
		{
			return;
		}

		MerchantRelicEntry chosenSlot = stockedRelics[Owner.PlayerRng.Rewards.NextInt(stockedRelics.Count)];
		HashSet<ModelId> shopExistingIds = new(stockedRelics.Where(e => e.Model != null).Select(e => e.Model!.Id));
		RelicModel? chaosRelic = PickSafeChaosRelic(Owner, candidate => !shopExistingIds.Contains(candidate.Id));
		if (chaosRelic != null)
		{
			AccessTools.Method(typeof(MerchantRelicEntry), "SetModel", [typeof(RelicModel)])
				?.Invoke(chosenSlot, [chaosRelic.ToMutable()]);
		}

		_chaosHalfPriceEntryId = chosenSlot.Id;
		chosenSlot.CalcCost();
		chosenSlot.OnMerchantInventoryUpdated();

		if (LocalContext.IsMe(Owner))
		{
			ConsumableManager.RefreshCurrentMerchantPrices();
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.65f);
	}

	private async Task TriggerTreasureChaosSurpriseAsync()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.68f);

		int roll = Owner.PlayerRng.Rewards.NextInt(0, 3);
		switch (roll)
		{
			case 0:
				await PlayerCmd.GainGold(DynamicVars["TreasureGold"].BaseValue, Owner);
				break;
			case 1:
				await GrantCrossClassUpgradedCardAsync(Owner, Owner.PlayerRng.Rewards);
				break;
			default:
				bool gotPotion = await GrantOrReforgeRarePotionAsync(Owner, Owner.PlayerRng.Rewards, allowReforgeIfFull: false);
				if (!gotPotion)
				{
					await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["FallbackSoulHearts"].IntValue);
				}
				break;
		}
	}

	private static async Task GrantCrossClassUpgradedCardAsync(Player player, Rng rng)
	{
		CardPoolModel? ownPool = player.Character?.CardPool;
		List<CardModel> candidates = [];
		foreach (CardPoolModel pool in ModelDb.AllCharacterCardPools)
		{
			if (pool == ownPool)
			{
				continue;
			}

			foreach (CardModel card in pool.AllCards)
			{
				if (card.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare
					&& card.Type is CardType.Attack or CardType.Skill or CardType.Power)
				{
					candidates.Add(card);
				}
			}
		}

		if (candidates.Count == 0)
		{
			return;
		}

		CardModel canonical = candidates[rng.NextInt(candidates.Count)];
		CardModel created = player.RunState.CreateCard(canonical, player);
		if (created.IsUpgradable)
		{
			CardCmd.Upgrade(created);
		}

		CardPileAddResult addResult = await CardPileCmd.Add(created, PileType.Deck);
		CardCmd.PreviewCardPileAdd(addResult);
	}

	private static async Task<bool> GrantOrReforgeRarePotionAsync(Player player, Rng rng, bool allowReforgeIfFull)
	{
		List<PotionModel> rarePotions = [];
		HashSet<ModelId> seen = [];

		void CollectRare(IEnumerable<PotionModel> source)
		{
			foreach (PotionModel potion in source)
			{
				if (potion.Rarity == PotionRarity.Rare && potion is not IsaacConsumable && seen.Add(potion.Id))
				{
					rarePotions.Add(potion);
				}
			}
		}

		CollectRare(ModelDb.PotionPool<SharedPotionPool>().AllPotions);
		if (player.Character?.PotionPool != null)
		{
			CollectRare(player.Character.PotionPool.AllPotions);
		}
		if (rarePotions.Count == 0)
		{
			CollectRare(ModelDb.AllPotions);
		}
		if (rarePotions.Count == 0)
		{
			return false;
		}

		PotionModel chosen = rarePotions[rng.NextInt(rarePotions.Count)];
		if (player.HasOpenPotionSlots)
		{
			await PotionCmd.TryToProcure(chosen.ToMutable(), player);
			return true;
		}

		if (!allowReforgeIfFull)
		{
			return false;
		}

		PotionModel? toReforge = player.Potions.FirstOrDefault(p => p.Rarity != PotionRarity.Rare)
			?? player.Potions.FirstOrDefault();
		if (toReforge == null)
		{
			return false;
		}

		int slotIndex = player.GetPotionSlotIndex(toReforge);
		await PotionCmd.Discard(toReforge);
		await PotionCmd.TryToProcure(chosen.ToMutable(), player, slotIndex);
		return true;
	}
}
