using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Rewards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Centralized drop selection for TrinketRewards using deterministic per-room RNG for multiplayer consistency.
/// </summary>
public static class TrinketDropService
{
	/// <summary>
	/// Tuned drop rates by room type: Normal combat 5%, Elite 10%, Boss 20%, Treasure 20%.
	/// </summary>
	public static int NormalCombatDropChancePercent { get; set; } = 5;

	public static int EliteCombatDropChancePercent { get; set; } = 10;

	public static int BossCombatDropChancePercent { get; set; } = 20;

	public static int TreasureDropChancePercent { get; set; } = 20;

	public static int GetDropChancePercent(AbstractRoom? room)
	{
		if (room == null)
		{
			return 0;
		}
		if (room is TreasureRoom || room.RoomType == RoomType.Treasure)
		{
			return TreasureDropChancePercent;
		}
		if (room is CombatRoom)
		{
			return room.RoomType switch
			{
				RoomType.Boss => BossCombatDropChancePercent,
				RoomType.Elite => EliteCombatDropChancePercent,
				RoomType.Monster => NormalCombatDropChancePercent,
				_ => NormalCombatDropChancePercent
			};
		}
		return 0;
	}

	public static void TryAddTrinketReward(RewardsSet rewardsSet)
	{
		AbstractRoom? room = rewardsSet.Room;
		Player player = rewardsSet.Player;
		if (room == null || player == null)
		{
			return;
		}

		int chance = GetDropChancePercent(room);
		if (chance <= 0)
		{
			return;
		}

		Rng roomDropRng = CreateRoomDropRng(player, room);
		if (chance < 100 && roomDropRng.NextInt(0, 100) >= chance)
		{
			return;
		}

		Rng playerPickRng = CreatePlayerPickRng(player, room);
		TrinketDefinition? picked = PickTrinket(player, playerPickRng);
		if (picked == null)
		{
			return;
		}

		rewardsSet.Rewards.Add(new TrinketReward(picked.Id, player));
		Log.Info($"[IsaacPlugin.Trinkets] Added TrinketReward '{picked.Id}' for player {player.NetId} in {room.RoomType}.");
	}

	public static TrinketDefinition? PickTrinket(Player player, Rng rng)
	{
		IReadOnlyList<TrinketDefinition> enabled = TrinketRegistry.GetEnabled();
		if (enabled.Count == 0)
		{
			return null;
		}

		TrinketSlotState? equipped = TrinketManager.GetEquippedTrinket(player);
		List<TrinketDefinition> candidates = enabled.Where((TrinketDefinition d) => equipped == null || d.Id != equipped.Definition.Id).ToList();
		if (candidates.Count == 0)
		{
			candidates = enabled.ToList();
		}
		return candidates[rng.NextInt(0, candidates.Count)];
	}

	/// <summary>
	/// Room-level deterministic RNG (shared across all players in the same room) so either everyone drops a trinket or nobody does.
	/// </summary>
	private static Rng CreateRoomDropRng(Player player, AbstractRoom room)
	{
		ulong seed = unchecked((ulong)(
			(long)player.RunState.Rng.Seed
			+ (long)StringHelper.GetDeterministicHashCode("isaac_trinket_room_drop")
			+ player.RunState.CurrentActIndex * 1000003L
			+ player.RunState.TotalFloor * 7919L
			+ (player.RunState.CurrentMapCoord?.row ?? 0) * 104729L
			+ (player.RunState.CurrentMapCoord?.col ?? 0) * 131071L
			+ (int)room.RoomType * 997L));
		return new Rng(seed);
	}

	/// <summary>
	/// Per-player deterministic RNG for rolling which trinket each player receives when a room drops trinkets.
	/// </summary>
	private static Rng CreatePlayerPickRng(Player player, AbstractRoom room)
	{
		ulong seed = unchecked((ulong)(
			(long)player.RunState.Rng.Seed
			+ (long)player.RunState.GetPlayerSlotIndex(player) * 65537L
			+ (long)StringHelper.GetDeterministicHashCode("isaac_trinket_player_pick")
			+ player.RunState.CurrentActIndex * 1000033L
			+ player.RunState.TotalFloor * 15485863L
			+ (player.RunState.CurrentMapCoord?.row ?? 0) * 2654435761L
			+ (player.RunState.CurrentMapCoord?.col ?? 0) * 2246822519L
			+ (int)room.RoomType * 3266489917L));
		return new Rng(seed);
	}
}
