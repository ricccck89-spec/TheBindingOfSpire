using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Entities;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Nodes.Screens.TreasureRoomRelic;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Shared relic reroll helper reused by both <see cref="BindingOfTheSpire.Relics.D6"/>
/// and the Perthro rune, keeping multiplayer lockstep sync via <see cref="RewardSyncHelper"/>.
/// </summary>
public static class RelicRerollHelper
{
	public static bool TryDetectRerollContext(Player? owner, out int mode, out int rewardRelicCount)
	{
		mode = -1;
		rewardRelicCount = 0;
		if (owner == null)
		{
			return false;
		}

		IOverlayScreen? overlayScreen = NOverlayStack.Instance?.Peek();
		if (overlayScreen is NRewardsScreen rewardsScreen)
		{
			List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			int count = rewardButtons.Count((Control b) => b is NRewardButton nb && nb.Reward is RelicReward r && !r.SuccessfullySelected);
			if (count > 0)
			{
				mode = D6RerollAction.ModeRewards;
				rewardRelicCount = count;
				return true;
			}
		}

		AbstractRoom? currentRoom = owner.RunState?.CurrentRoom;
		if (currentRoom is MerchantRoom)
		{
			IReadOnlyList<MerchantRelicEntry>? relicEntries = NMerchantRoom.Instance?.Inventory?.Inventory?.RelicEntries;
			if (relicEntries != null && relicEntries.Any((MerchantRelicEntry e) => e.IsStocked && e.Model != null))
			{
				mode = D6RerollAction.ModeShop;
				return true;
			}
		}
		else if (currentRoom is EventRoom eventRoom && (eventRoom.CanonicalEvent is IsaacDevilRoom || eventRoom.CanonicalEvent is IsaacAngelRoom))
		{
			IReadOnlyList<PactRelicOffer>? entries = SanctumEventView.Instance?.Inventory?.SanctumOfferBoard?.DevilRelicEntries;
			if (entries != null && entries.Any((PactRelicOffer e) => e.IsStocked))
			{
				mode = (eventRoom.CanonicalEvent is IsaacAngelRoom) ? D6RerollAction.ModeAngelRoom : D6RerollAction.ModeDevilRoom;
				return true;
			}
		}
		else if (currentRoom is TreasureRoom)
		{
			IReadOnlyList<RelicModel>? treasureRelics = RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics;
			if (treasureRelics != null && treasureRelics.Count > 0)
			{
				mode = D6RerollAction.ModeTreasureRoom;
				return true;
			}
		}

		return false;
	}

	public static bool CanRerollCurrentContext(Player? owner)
	{
		if (owner == null)
		{
			return false;
		}
		if (LocalContext.IsMe(owner))
		{
			return TryDetectRerollContext(owner, out _, out _);
		}
		// Non-local peers during networked lockstep action validation allow the context check;
		// the authoritative UI/reward state validates on the issuing client.
		AbstractRoom? room = owner.RunState?.CurrentRoom;
		return room is MerchantRoom
			|| room is TreasureRoom
			|| room is CombatRoom
			|| (room is EventRoom ev && (ev.CanonicalEvent is IsaacDevilRoom || ev.CanonicalEvent is IsaacAngelRoom));
	}

	public static bool ExecuteRerollByMode(Player owner, int mode, int rewardRelicCount, string sourceName = "RelicReroll")
	{
		return ExecuteRerollByMode(owner, mode, rewardRelicCount, sourceName, preserveMinRarity: false, rollLuckySixUpgrade: false);
	}

	public static bool ExecuteRerollByMode(
		Player owner,
		int mode,
		int rewardRelicCount,
		string sourceName,
		bool preserveMinRarity,
		bool rollLuckySixUpgrade)
	{
		if (owner == null)
		{
			return false;
		}

		if (mode == D6RerollAction.ModeCardRewards)
		{
			return ExecuteCardRewardReroll(owner, rewardRelicCount, sourceName);
		}

		bool luckySix = false;
		if (rollLuckySixUpgrade)
		{
			luckySix = mode == D6RerollAction.ModeTreasureRoom
				? owner.RunState.Rng.TreasureRoomRelics.NextInt(6) == 5
				: owner.PlayerRng.Rewards.NextInt(6) == 5;
			if (luckySix)
			{
				Log.Info($"[{sourceName}] Rolled Lucky Six! Promoting rerolled relic rarity tier.");
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.58f);
			}
		}

		if (mode == D6RerollAction.ModeRewards)
		{
			if (rewardRelicCount <= 0)
			{
				return false;
			}
			Log.Info($"[{sourceName}] Reroll in combat reward screen (count={rewardRelicCount}, preserveMin={preserveMinRarity}, luckySix={luckySix}).");
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);

			List<RelicRarity> originalRarities = CollectPendingRewardRelicRarities(owner, rewardRelicCount);
			List<RelicModel> rolledRelics = new List<RelicModel>(rewardRelicCount);
			for (int i = 0; i < rewardRelicCount; i++)
			{
				RelicRarity baseRolled = RelicFactory.RollRarity(owner.PlayerRng.Rewards);
				RelicRarity orig = i < originalRarities.Count ? originalRarities[i] : RelicRarity.Common;
				RelicRarity targetRarity = ResolveTargetRarity(orig, baseRolled, preserveMinRarity, luckySix);
				rolledRelics.Add(RelicFactory.PullNextRelicFromBack(owner, targetRarity, (RelicModel _) => true).ToMutable());
			}
			bool updatedSyncedSet = false;
			if (RewardSyncHelper.TryGetTopRewardsSet(owner, out RewardsSet? syncedRewardsSet, out _) && syncedRewardsSet != null)
			{
				int syncIdx = 0;
				foreach (Reward r in syncedRewardsSet.Rewards)
				{
					if (syncIdx >= rolledRelics.Count)
					{
						break;
					}
					if (r is RelicReward relicReward && !relicReward.SuccessfullySelected)
					{
						AccessTools.Field(typeof(RelicReward), "_relic").SetValue(relicReward, rolledRelics[syncIdx++]);
						updatedSyncedSet = true;
					}
				}
			}
			if (LocalContext.IsMe(owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
			{
				List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
				int idx = 0;
				foreach (Control rewardButton in rewardButtons)
				{
					if (idx >= rolledRelics.Count)
					{
						break;
					}
					if (rewardButton is NRewardButton nRewardButton && nRewardButton.Reward is RelicReward relicReward && !relicReward.SuccessfullySelected)
					{
						if (!updatedSyncedSet)
						{
							AccessTools.Field(typeof(RelicReward), "_relic").SetValue(relicReward, rolledRelics[idx]);
						}
						idx++;
						Control iconContainer = AccessTools.FieldRefAccess<NRewardButton, Control>(nRewardButton, "_iconContainer");
						if (iconContainer.GetChildCount() > 0)
						{
							iconContainer.RemoveChild(iconContainer.GetChild(0));
						}
						AccessTools.Method(typeof(NRewardButton), "Reload").Invoke(nRewardButton, Array.Empty<object>());
					}
				}
			}
			return true;
		}
		if (mode == D6RerollAction.ModeShop)
		{
			Log.Info($"[{sourceName}] Reroll in shop room (luckySix={luckySix}).");
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);
			if (LocalContext.IsMe(owner) && NMerchantRoom.Instance?.Inventory?.Inventory != null)
			{
				IReadOnlyList<MerchantRelicEntry> relicEntries = NMerchantRoom.Instance.Inventory.Inventory.RelicEntries;
				Control relicContainer = AccessTools.FieldRefAccess<NMerchantInventory, Control>(NMerchantRoom.Instance.Inventory, "_relicContainer");
				int index2 = 0;
				foreach (MerchantRelicEntry relicEntry2 in relicEntries)
				{
					if (relicEntry2.IsStocked && relicEntry2.Model != null)
					{
						RelicRarity origRarity = relicEntry2.Model.Rarity;
						RelicRarity rarity = luckySix ? PromoteRarityOneStep(origRarity) : origRarity;
						AccessTools.Method(typeof(MerchantRelicEntry), "FillSlot", new Type[2]
						{
							typeof(RelicRarity),
							typeof(IEnumerable<RelicModel>)
						}).Invoke(relicEntry2, new object?[2] { rarity, null });
						if (index2 < relicContainer.GetChildCount())
						{
							NMerchantRelic merchantRelic2 = relicContainer.GetChild<NMerchantRelic>(index2);
							AccessTools.Method(typeof(NMerchantRelic), "UpdateVisual").Invoke(merchantRelic2, Array.Empty<object>());
						}
					}
					index2++;
				}
			}
			return true;
		}
		if (mode == D6RerollAction.ModeDevilRoom || mode == D6RerollAction.ModeAngelRoom)
		{
			bool isAngel = mode == D6RerollAction.ModeAngelRoom;
			Log.Info($"[{sourceName}] {(isAngel ? "Reroll in angel room." : "Reroll in devil room.")} (luckySix={luckySix})");
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);
			if (LocalContext.IsMe(owner) && SanctumEventView.Instance?.Inventory?.SanctumOfferBoard != null && NEventRoom.Instance != null)
			{
				IReadOnlyList<PactRelicOffer> devilRelicEntries = SanctumEventView.Instance.Inventory.SanctumOfferBoard.DevilRelicEntries;
				Control devilRelicContainer = AccessTools.FieldRefAccess<NMerchantInventory, Control>(SanctumEventView.Instance.Inventory, "_relicContainer");
				int index1 = 0;
				List<ModelId>? sourcePool = isAngel ? IsaacPlugin.modSave.AngelRelicPool : IsaacPlugin.modSave.DevilRelicPool;
				if (sourcePool == null || sourcePool.Count == 0)
				{
					sourcePool = isAngel ? IsaacPlugin.BuildAngelPoolSnapshot() : IsaacPlugin.BuildDevilPoolSnapshot();
					if (isAngel)
					{
						IsaacPlugin.modSave.AngelRelicPool = sourcePool;
					}
					else
					{
						IsaacPlugin.modSave.DevilRelicPool = sourcePool;
					}
				}
				List<ModelId> pool = sourcePool
					.Where((ModelId id) => !owner.Relics.Any((RelicModel r) => r.Id.Equals(id)))
					.Distinct()
					.ToList();
				if (pool.Count < 4)
				{
					foreach (ModelId fallbackId in (isAngel ? IsaacPlugin.BuildAngelPoolSnapshot() : IsaacPlugin.BuildDevilPoolSnapshot()))
					{
						if (!pool.Contains(fallbackId) && !owner.Relics.Any((RelicModel r) => r.Id.Equals(fallbackId)))
						{
							pool.Add(fallbackId);
						}
					}
				}
				while (pool.Count < 4)
				{
					pool.Add(ModelDb.GetId<Circlet>());
				}
				if (luckySix)
				{
					List<ModelId> highTier = pool
						.Where(id => DevilAngelPoolHelper.GetQualityTier(id) >= DevilAngelPoolHelper.QualityTier.Q3)
						.ToList();
					if (highTier.Count >= Math.Max(1, devilRelicEntries.Count))
					{
						pool = highTier;
					}
				}
				pool = DevilAngelPoolHelper.PickWeightedRelics(
					pool,
					Math.Max(1, devilRelicEntries.Count),
					((EventModel)AccessTools.Field(typeof(NEventRoom), "_event").GetValue(NEventRoom.Instance)).Rng,
					maxQ4PerRoom: luckySix ? 2 : 1);
				foreach (PactRelicOffer relicEntry in devilRelicEntries)
				{
					if (relicEntry.IsStocked)
					{
						ModelId modelId = pool[index1];
						if (sourcePool.Contains(modelId))
						{
							sourcePool.Remove(modelId);
						}
						relicEntry.AssignRelic(ModelDb.GetById<RelicModel>(modelId).ToMutable());
						if (index1 < devilRelicContainer.GetChildCount())
						{
							PactRelicWidget merchantRelic = devilRelicContainer.GetChild<PactRelicWidget>(index1);
							AccessTools.Method(typeof(PactRelicWidget), "UpdateVisual").Invoke(merchantRelic, Array.Empty<object>());
						}
					}
					index1++;
				}
			}
			return true;
		}
		if (mode == D6RerollAction.ModeTreasureRoom)
		{
			if (RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics == null || RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics.Count <= 0)
			{
				return false;
			}
			Log.Info($"[{sourceName}] Reroll in treasure room (preserveMin={preserveMinRarity}, luckySix={luckySix}).");
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);
			int relicSize = RunManager.Instance.TreasureRoomRelicSynchronizer.CurrentRelics.Count;
			List<RelicModel> currentRelics = AccessTools.FieldRefAccess<TreasureRoomRelicSynchronizer, List<RelicModel>>(RunManager.Instance.TreasureRoomRelicSynchronizer, "_currentRelics");
			List<RelicRarity> originalRarities = currentRelics.Select(r => r.Rarity).ToList();
			List<RelicModel> relics = new List<RelicModel>(relicSize);
			for (int i = 0; i < relicSize; i++)
			{
				RelicRarity baseRolled = RelicFactory.RollRarity(owner.RunState.Rng.TreasureRoomRelics);
				RelicRarity orig = i < originalRarities.Count ? originalRarities[i] : RelicRarity.Common;
				RelicRarity targetRarity = ResolveTargetRarity(orig, baseRolled, preserveMinRarity, luckySix);
				relics.Add(RelicFactory.PullNextRelicFromBack(owner, targetRarity, (RelicModel _) => true));
			}
			currentRelics.Clear();
			currentRelics.AddRange(relics);
			NTreasureRoom? treasureRoomNode = NRun.Instance?.TreasureRoom;
			if (treasureRoomNode != null)
			{
				NTreasureRoomRelicCollection relicCollection = AccessTools.FieldRefAccess<NTreasureRoom, NTreasureRoomRelicCollection>(treasureRoomNode, "_relicCollection");
				if (relicCollection != null)
				{
					IReadOnlyList<NTreasureRoomRelicHolder>? holders = relicCollection.HoldersInUse;
					if (holders != null && holders.Count == relics.Count)
					{
						for (int i = 0; i < relics.Count; i++)
						{
							holders[i].Initialize(relics[i], owner.RunState);
						}
					}
					else
					{
						relicCollection.InitializeRelics();
					}
				}
			}
			return true;
		}
		return false;
	}

	private static bool ExecuteCardRewardReroll(Player owner, int cardRewardCount, string sourceName)
	{
		if (cardRewardCount <= 0)
		{
			return false;
		}

		Log.Info($"[{sourceName}] Reroll card rewards in combat reward screen (count={cardRewardCount}).");
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.72f);

		bool updatedSyncedSet = false;
		int rerolledCount = 0;
		if (RewardSyncHelper.TryGetTopRewardsSet(owner, out RewardsSet? syncedRewardsSet, out _) && syncedRewardsSet != null)
		{
			foreach (Reward r in syncedRewardsSet.Rewards)
			{
				if (rerolledCount >= cardRewardCount)
				{
					break;
				}
				if (r is CardReward cardReward && !cardReward.SuccessfullySelected)
				{
					if (RerollSingleCardReward(owner, cardReward))
					{
						updatedSyncedSet = true;
						rerolledCount++;
					}
				}
			}
		}

		if (LocalContext.IsMe(owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			int localIdx = 0;
			foreach (Control rewardButton in rewardButtons)
			{
				if (localIdx >= cardRewardCount)
				{
					break;
				}
				if (rewardButton is NRewardButton nRewardButton && nRewardButton.Reward is CardReward cardReward && !cardReward.SuccessfullySelected)
				{
					if (!updatedSyncedSet)
					{
						if (RerollSingleCardReward(owner, cardReward))
						{
							rerolledCount++;
						}
					}
					localIdx++;
					AccessTools.Method(typeof(NRewardButton), "Reload")?.Invoke(nRewardButton, Array.Empty<object>());
				}
			}
		}

		return rerolledCount > 0;
	}

	private static bool RerollSingleCardReward(Player owner, CardReward cardReward)
	{
		int existingCount = cardReward.Cards.Count();
		int optionCount = existingCount > 0 ? existingCount : 3;
		CardCreationOptions options = cardReward.Options;
		List<CardCreationResult> newCards = CardFactory.CreateForReward(owner, optionCount, options).ToList();
		if (newCards.Count == 0)
		{
			return false;
		}

		List<CardCreationResult> cardsField = AccessTools.FieldRefAccess<CardReward, List<CardCreationResult>>(cardReward, "_cards");
		cardsField.Clear();
		cardsField.AddRange(newCards);
		cardReward.MarkContentAsSeen();
		return true;
	}

	private static List<RelicRarity> CollectPendingRewardRelicRarities(Player owner, int expectedCount)
	{
		List<RelicRarity> rarities = new List<RelicRarity>(expectedCount);
		if (RewardSyncHelper.TryGetTopRewardsSet(owner, out RewardsSet? syncedRewardsSet, out _) && syncedRewardsSet != null)
		{
			foreach (Reward r in syncedRewardsSet.Rewards)
			{
				if (rarities.Count >= expectedCount)
				{
					break;
				}
				if (r is RelicReward rr && !rr.SuccessfullySelected)
				{
					rarities.Add(rr.Relic?.Rarity ?? RelicRarity.Common);
				}
			}
		}
		else if (LocalContext.IsMe(owner) && NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			List<Control> rewardButtons = AccessTools.FieldRefAccess<NRewardsScreen, List<Control>>(rewardsScreen, "_rewardButtons");
			foreach (Control button in rewardButtons)
			{
				if (rarities.Count >= expectedCount)
				{
					break;
				}
				if (button is NRewardButton { Reward: RelicReward rr } && !rr.SuccessfullySelected)
				{
					rarities.Add(rr.Relic?.Rarity ?? RelicRarity.Common);
				}
			}
		}
		return rarities;
	}

	private static int StandardRarityRank(RelicRarity rarity)
	{
		return rarity switch
		{
			RelicRarity.Common => 0,
			RelicRarity.Uncommon => 1,
			RelicRarity.Rare => 2,
			_ => -1
		};
	}

	private static RelicRarity PromoteRarityOneStep(RelicRarity rarity)
	{
		return rarity switch
		{
			RelicRarity.Common => RelicRarity.Uncommon,
			RelicRarity.Uncommon => RelicRarity.Rare,
			_ => rarity
		};
	}

	private static RelicRarity ResolveTargetRarity(RelicRarity originalRarity, RelicRarity rolledRarity, bool preserveMinRarity, bool luckySix)
	{
		if (!preserveMinRarity && !luckySix)
		{
			return rolledRarity;
		}

		int origRank = StandardRarityRank(originalRarity);
		if (origRank < 0)
		{
			// Shop / Event / Ancient 等特殊稀有度保留原稀有度池
			return preserveMinRarity ? originalRarity : rolledRarity;
		}

		RelicRarity result = StandardRarityRank(rolledRarity) >= 0 ? rolledRarity : originalRarity;
		if (preserveMinRarity && StandardRarityRank(result) < origRank)
		{
			result = originalRarity;
		}
		if (luckySix)
		{
			result = PromoteRarityOneStep(result);
		}
		return result;
	}

	public static bool ExecuteCurrentContext(Player owner, string sourceName = "Perthro")
	{
		if (owner == null)
		{
			return false;
		}
		if (LocalContext.IsMe(owner))
		{
			if (!TryDetectRerollContext(owner, out int mode, out int rewardCount))
			{
				return false;
			}
			return ExecuteRerollByMode(owner, mode, rewardCount, sourceName);
		}
		// Fallback on remote peers during multiplayer lockstep: advance shared pools identically where applicable
		AbstractRoom? room = owner.RunState?.CurrentRoom;
		if (room is TreasureRoom)
		{
			return ExecuteRerollByMode(owner, D6RerollAction.ModeTreasureRoom, 0, sourceName);
		}
		if (room is MerchantRoom)
		{
			return ExecuteRerollByMode(owner, D6RerollAction.ModeShop, 0, sourceName);
		}
		if (room is EventRoom ev && (ev.CanonicalEvent is IsaacDevilRoom || ev.CanonicalEvent is IsaacAngelRoom))
		{
			int mode = ev.CanonicalEvent is IsaacAngelRoom ? D6RerollAction.ModeAngelRoom : D6RerollAction.ModeDevilRoom;
			return ExecuteRerollByMode(owner, mode, 0, sourceName);
		}
		// Rewards screen on remote peer: advance owner's reward RNG / synced RewardsSet
		if (RewardSyncHelper.TryGetTopRewardsSet(owner, out RewardsSet? syncedRewardsSet, out _) && syncedRewardsSet != null)
		{
			int count = syncedRewardsSet.Rewards.Count((Reward r) => r is RelicReward && !r.SuccessfullySelected);
			if (count > 0)
			{
				return ExecuteRerollByMode(owner, D6RerollAction.ModeRewards, count, sourceName);
			}
		}
		return true;
	}
}
