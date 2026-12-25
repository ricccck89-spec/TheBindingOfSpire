using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Rewards;
using BindingOfTheSpire.Trinkets;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Applies R Key NG+ Loop reward enhancements:
/// - Elite combats drop an extra Isaac consumable or trinket reward.
/// - Boss combats grant every player an extra Rare relic reward.
/// </summary>
public static class RKeyLoopHook
{
	[HarmonyPatch(typeof(RewardsSet), "WithRewardsFromRoom")]
	public static class PatchWithRewardsFromRoom
	{
		public static void Postfix(RewardsSet __instance)
		{
			Player? player = __instance.Player;
			if (player == null || !RKey.IsRunInLoop(player.RunState))
			{
				return;
			}

			if (__instance.Room is not CombatRoom combatRoom)
			{
				return;
			}

			if (combatRoom.RoomType == RoomType.Elite)
			{
				AddLoopEliteBonusReward(__instance, player, combatRoom);
			}
			else if (combatRoom.RoomType == RoomType.Boss)
			{
				RelicModel rareRelic = RelicFactory.PullNextRelicFromBack(player, RelicRarity.Rare, _ => true).ToMutable();
				__instance.Rewards.Add(new RelicReward(rareRelic, player));
			}
		}

		private static void AddLoopEliteBonusReward(RewardsSet rewardsSet, Player player, CombatRoom combatRoom)
		{
			Rng rng = CreateLoopRewardRng(player, combatRoom);
			bool dropTrinket = rng.NextBool();

			if (dropTrinket)
			{
				TrinketDefinition? trinket = TrinketDropService.PickTrinket(player, rng);
				if (trinket != null)
				{
					rewardsSet.Rewards.Add(new TrinketReward(trinket.Id, player));
					return;
				}
			}

			List<ConsumableDefinition> pool = ConsumableRegistry.All
				.Where(d => d.IdEntry != "ISAAC_TAROT_JUDGEMENT_REVERSED")
				.ToList();
			if (pool.Count > 0)
			{
				ConsumableDefinition picked = pool[rng.NextInt(0, pool.Count)];
				if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is PotionModel potion)
				{
					rewardsSet.Rewards.Add(new PotionReward(potion, player));
					return;
				}
			}

			TrinketDefinition? fallbackTrinket = TrinketDropService.PickTrinket(player, rng);
			if (fallbackTrinket != null)
			{
				rewardsSet.Rewards.Add(new TrinketReward(fallbackTrinket.Id, player));
			}
		}

		private static Rng CreateLoopRewardRng(Player player, CombatRoom room)
		{
			uint seed = unchecked(
				(uint)player.RunState.Rng.Seed
				+ (uint)player.RunState.GetPlayerSlotIndex(player) * 49157u
				+ (uint)StringHelper.GetDeterministicHashCode("isaac_rkey_loop_elite")
				+ (uint)(player.RunState.CurrentActIndex * 1000037)
				+ (uint)(player.RunState.TotalFloor * 8191)
				+ (uint)(player.RunState.CurrentMapCoord?.row ?? 0) * 257u
				+ (uint)((player.RunState.CurrentMapCoord?.col ?? 0) * 1009)
				+ (uint)((int)room.RoomType * 41));
			return new Rng(seed);
		}
	}
}
