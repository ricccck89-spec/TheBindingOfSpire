using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Rewards;
using BindingOfTheSpire.Trinkets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

public class RewardChoiceSyncHook
{
	[HarmonyPatch(typeof(RewardsSet), "WithRewardsFromRoom")]
	public static class PatchWithRewardsFromRoom
	{
		public static void Postfix(RewardsSet __instance)
		{
			List<Reward> rewards = __instance.Rewards;
			Player player = __instance.Player;
			Rng soulHeartRng = __instance.Room is TreasureRoom
				? GetTreasureSoulHeartRng(player)
				: GetCombatSoulHeartRng(player, __instance.Room);

			if (soulHeartRng.NextInt(0, 100) < 20)
			{
				rewards.Add(new SoulShieldDrop(soulHeartRng.NextInt(3, 14), player));
			}

			if (player.Relics != null)
			{
				if (__instance.Room is CombatRoom { RoomType: RoomType.Boss }
					&& player.Relics.OfType<TheresOptions>().FirstOrDefault() is { } theresOptions)
				{
					theresOptions.Flash();
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.56f, 1.0f, 120);
					rewards.Add(new RelicReward(player));
				}

				if (__instance.Room is TreasureRoom or CombatRoom { RoomType: RoomType.Elite }
					&& player.Relics.OfType<MoreOptions>().FirstOrDefault() is { } moreOptions)
				{
					moreOptions.Flash();
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.56f, 1.08f, 120);
					rewards.Add(new RelicReward(player));
				}
			}

			TrinketDropService.TryAddTrinketReward(__instance);
			TryAddBombReward(__instance);

			if (__instance.Room is CombatRoom { RoomType: RoomType.Boss }
				&& player.Relics != null
				&& player.Relics.OfType<VanishingTwin>().FirstOrDefault(r => r.PendingDoubleReward) is { } vanishingTwin)
			{
				DoubleBossRewards(__instance, player, vanishingTwin);
			}
		}

		private static void DoubleBossRewards(RewardsSet rewardsSet, Player player, VanishingTwin twin)
		{
			twin.MarkConsumed();
			twin.Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GOLD_CHEST_OPEN, 0.65f, 1.05f, 100);

			List<Reward> snapshot = rewardsSet.Rewards.ToList();
			foreach (Reward reward in snapshot)
			{
				Reward? extra = reward switch
				{
					GoldReward gold => new GoldReward(gold.Amount, player),
					RelicReward => new RelicReward(player),
					PotionReward => new PotionReward(player),
					CardReward card => new CardReward(
						card.Cards.Select(c => (MegaCrit.Sts2.Core.Models.CardModel)c.ClonePreservingMutability()).ToList(),
						card.Options.Source,
						player,
						card.RerollOptions),
					BombReward bomb => new BombReward(bomb.Amount, player),
					SoulShieldDrop soul => new SoulShieldDrop(soul.Amount, player),
					TrinketReward trinket => new TrinketReward(trinket.TrinketId, player),
					_ => null
				};

				if (extra != null)
				{
					rewardsSet.Rewards.Add(extra);
				}
			}
		}

		private static void TryAddBombReward(RewardsSet rewardsSet)
		{
			if (rewardsSet.Room is not CombatRoom combatRoom)
			{
				return;
			}

			int chance = combatRoom.RoomType switch
			{
				RoomType.Boss => 50,
				RoomType.Elite => 40,
				RoomType.Monster => 25,
				_ => 25
			};

			Player player = rewardsSet.Player;
			Rng rng = GetCombatBombRng(player, combatRoom);
			if (rng.NextInt(0, 100) >= chance)
			{
				return;
			}

			int amount = combatRoom.RoomType switch
			{
				RoomType.Boss => 2,
				RoomType.Elite => rng.NextInt(1, 3),
				_ => 1
			};

			rewardsSet.Rewards.Add(new BombReward(amount, player));
		}

		private static Rng GetCombatBombRng(Player player, CombatRoom room)
		{
			uint seed = unchecked(
				(uint)player.RunState.Rng.Seed
				+ (uint)player.RunState.GetPlayerSlotIndex(player) * 65537u
				+ (uint)StringHelper.GetDeterministicHashCode("isaac_bomb_drop")
				+ (uint)(player.RunState.CurrentActIndex * 1000033)
				+ (uint)(player.RunState.TotalFloor * 7919)
				+ (uint)(player.RunState.CurrentMapCoord?.row ?? 0) * 131u
				+ (uint)((player.RunState.CurrentMapCoord?.col ?? 0) * 997)
				+ (uint)((int)room.RoomType * 31));

			return new Rng(seed);
		}

		private static Rng GetCombatSoulHeartRng(Player player, AbstractRoom? room)
		{
			uint seed = unchecked(
				(uint)player.RunState.Rng.Seed
				+ (uint)player.RunState.GetPlayerSlotIndex(player) * 32771u
				+ (uint)StringHelper.GetDeterministicHashCode("soul_heart_combat")
				+ (uint)(player.RunState.CurrentActIndex * 1000039)
				+ (uint)(player.RunState.TotalFloor * 6151)
				+ (uint)(player.RunState.CurrentMapCoord?.row ?? 0) * 197u
				+ (uint)((player.RunState.CurrentMapCoord?.col ?? 0) * 829)
				+ (uint)((int)(room?.RoomType ?? RoomType.Unassigned) * 53));

			return new Rng(seed);
		}

		private static Rng GetTreasureSoulHeartRng(Player player)
		{
			uint seed = unchecked(
				(uint)player.RunState.Rng.Seed
				+ (uint)player.RunState.GetPlayerSlotIndex(player)
				+ (uint)StringHelper.GetDeterministicHashCode("soul_heart_treasure")
				+ (uint)(player.RunState.CurrentActIndex * 1000003)
				+ (uint)(player.RunState.CurrentMapCoord?.row ?? 0)
				+ (uint)((player.RunState.CurrentMapCoord?.col ?? 0) * 131));

			return new Rng(seed);
		}
	}
}
