using System;
using System.Collections.Generic;
using System.Linq;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Manages per-player equipped trinket slots for the current run, completely separate from Relics and Potions.
/// </summary>
public static class TrinketManager
{
	public static int DefaultMaxSlots { get; set; } = 1;

	private static readonly Dictionary<ulong, List<TrinketSlotState>> _slotsByPlayer = new Dictionary<ulong, List<TrinketSlotState>>();

	private static readonly Dictionary<ulong, List<TrinketSlotState>> _swallowedByPlayer = new Dictionary<ulong, List<TrinketSlotState>>();

	/// <summary>
	/// Raised whenever a player's trinket slot changes. Second arg indicates whether UI should play equip/replace feedback.
	/// </summary>
	public static event Action<Player, bool>? TrinketChanged;

	public static TrinketSlotState? GetEquippedTrinket(Player? player)
	{
		if (player == null)
		{
			return null;
		}
		if (_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots) && slots.Count > 0)
		{
			return slots[0];
		}
		return null;
	}

	public static IReadOnlyList<TrinketSlotState> GetEquippedTrinkets(Player? player)
	{
		if (player == null)
		{
			return Array.Empty<TrinketSlotState>();
		}
		if (_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots))
		{
			return slots;
		}
		return Array.Empty<TrinketSlotState>();
	}

	public static IReadOnlyList<TrinketSlotState> GetSwallowedTrinkets(Player? player)
	{
		if (player == null)
		{
			return Array.Empty<TrinketSlotState>();
		}
		if (_swallowedByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots))
		{
			return slots;
		}
		return Array.Empty<TrinketSlotState>();
	}

	public static IReadOnlyList<TrinketSlotState> GetAllActiveTrinkets(Player? player)
	{
		if (player == null)
		{
			return Array.Empty<TrinketSlotState>();
		}
		IReadOnlyList<TrinketSlotState> equipped = GetEquippedTrinkets(player);
		IReadOnlyList<TrinketSlotState> swallowed = GetSwallowedTrinkets(player);
		if (swallowed.Count == 0)
		{
			return equipped;
		}
		if (equipped.Count == 0)
		{
			return swallowed;
		}
		List<TrinketSlotState> combined = new List<TrinketSlotState>(equipped.Count + swallowed.Count);
		combined.AddRange(equipped);
		combined.AddRange(swallowed);
		return combined;
	}

	public static bool HasSwallowedTrinket(Player? player, string? trinketId)
	{
		if (player == null || string.IsNullOrWhiteSpace(trinketId))
		{
			return false;
		}
		string normalized = trinketId.Trim().ToLowerInvariant();
		return GetSwallowedTrinkets(player).Any((TrinketSlotState s) => string.Equals(s.Definition.Id, normalized, StringComparison.Ordinal));
	}

	public static bool HasTrinket(Player? player, string? trinketId)
	{
		if (player == null || string.IsNullOrWhiteSpace(trinketId))
		{
			return false;
		}
		string normalized = trinketId.Trim().ToLowerInvariant();
		return GetAllActiveTrinkets(player).Any((TrinketSlotState s) => string.Equals(s.Definition.Id, normalized, StringComparison.Ordinal));
	}

	/// <summary>
	/// Swallows the player's currently equipped trinket (slot 0) into permanent run passives (used by Gulp!).
	/// Never calls OnUnequip so persistent passive effects remain active; prevents duplicate swallowing of the same trinket ID.
	/// </summary>
	public static bool TrySwallowEquippedTrinket(Player? player, out TrinketSlotState? swallowed)
	{
		swallowed = null;
		if (player == null || !_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots) || slots.Count == 0)
		{
			return false;
		}
		TrinketSlotState target = slots[0];
		slots.RemoveAt(0);
		List<TrinketSlotState> swallowedList = GetOrCreateSwallowedList(player.NetId);
		TrinketSlotState? existing = swallowedList.FirstOrDefault((TrinketSlotState s) => string.Equals(s.Definition.Id, target.Definition.Id, StringComparison.Ordinal));
		if (existing == null)
		{
			swallowedList.Add(target);
			swallowed = target;
			Log.Info($"[IsaacPlugin.Trinkets] Player {player.NetId} swallowed trinket '{target.Definition.Id}' (golden={target.RuntimeState.IsGolden}).");
		}
		else
		{
			if (target.RuntimeState.IsGolden && !existing.RuntimeState.IsGolden && existing.Definition.SupportsGolden)
			{
				existing.RuntimeState.IsGolden = true;
			}
			swallowed = existing;
			Log.Info($"[IsaacPlugin.Trinkets] Player {player.NetId} already swallowed '{target.Definition.Id}'; prevented duplicate passive stacking.");
		}
		SyncPlayerToSave(player);
		TrinketChanged?.Invoke(player, false);
		return true;
	}

	public static bool EquipTrinket(Player? player, string? trinketId, bool isGolden = false, Dictionary<string, int>? initialCounters = null)
	{
		return SwapTrinket(player, trinketId, isGolden, initialCounters, out _);
	}

	/// <summary>
	/// Equips a trinket for the player. If all slots are occupied, displaces slot 0 and returns its snapshot
	/// in <paramref name="displacedSlot"/> so callers (such as reward pickups) can place it back in the world.
	/// </summary>
	public static bool SwapTrinket(
		Player? player,
		string? trinketId,
		bool isGolden,
		Dictionary<string, int>? initialCounters,
		out SerializableTrinketSlot? displacedSlot)
	{
		displacedSlot = null;
		if (player == null)
		{
			return false;
		}
		if (!TrinketRegistry.TryGet(trinketId, out TrinketDefinition? def) || def == null)
		{
			Log.Warn($"[IsaacPlugin.Trinkets] Cannot equip unknown trinket '{trinketId}'.");
			return false;
		}
		if (!def.IsEnabled)
		{
			Log.Warn($"[IsaacPlugin.Trinkets] Trinket '{def.Id}' is disabled.");
			return false;
		}

		List<TrinketSlotState> slots = GetOrCreateSlotList(player.NetId);
		int maxSlots = Math.Max(1, DefaultMaxSlots);
		while (slots.Count >= maxSlots)
		{
			TrinketSlotState displaced = slots[0];
			slots.RemoveAt(0);
			displacedSlot ??= displaced.ToSerializable();
			InvokeUnequipSafely(player, displaced);
			Log.Info($"[IsaacPlugin.Trinkets] Player {player.NetId} swapped trinket '{displaced.Definition.Id}' with '{def.Id}'.");
		}

		TrinketRuntimeState runtimeState = new TrinketRuntimeState(isGolden && def.SupportsGolden, initialCounters);
		TrinketSlotState newSlot = new TrinketSlotState(def, def.EffectFactory(), runtimeState);
		slots.Add(newSlot);

		try
		{
			newSlot.Effect.OnEquip(player, newSlot.RuntimeState);
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin.Trinkets] OnEquip failed for '{def.Id}': {ex}");
		}

		SyncPlayerToSave(player);
		Log.Info($"[IsaacPlugin.Trinkets] Player {player.NetId} equipped trinket '{def.Id}' (golden={runtimeState.IsGolden}).");
		TrinketChanged?.Invoke(player, true);
		return true;
	}

	public static bool ReplaceTrinket(Player? player, string? trinketId, bool isGolden = false)
	{
		return EquipTrinket(player, trinketId, isGolden);
	}

	public static bool RemoveTrinket(Player? player, int slotIndex = 0)
	{
		if (player == null || !_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots))
		{
			return false;
		}
		if (slotIndex < 0 || slotIndex >= slots.Count)
		{
			return false;
		}

		TrinketSlotState removed = slots[slotIndex];
		slots.RemoveAt(slotIndex);
		InvokeUnequipSafely(player, removed);
		SyncPlayerToSave(player);
		Log.Info($"[IsaacPlugin.Trinkets] Player {player.NetId} removed trinket '{removed.Definition.Id}'.");
		TrinketChanged?.Invoke(player, false);
		return true;
	}

	public static void ClearTrinket(Player? player)
	{
		if (player == null)
		{
			return;
		}
		if (_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots) && slots.Count > 0)
		{
			List<TrinketSlotState> copy = new List<TrinketSlotState>(slots);
			slots.Clear();
			foreach (TrinketSlotState oldSlot in copy)
			{
				InvokeUnequipSafely(player, oldSlot);
			}
			SyncPlayerToSave(player);
			Log.Info($"[IsaacPlugin.Trinkets] Cleared trinket slots for player {player.NetId}.");
			TrinketChanged?.Invoke(player, false);
		}
		else
		{
			SyncPlayerToSave(player);
		}
	}

	public static void ClearCombatStates()
	{
		foreach (List<TrinketSlotState> slots in _slotsByPlayer.Values)
		{
			foreach (TrinketSlotState slot in slots)
			{
				slot.RuntimeState.ClearCombatState();
			}
		}
		foreach (List<TrinketSlotState> slots in _swallowedByPlayer.Values)
		{
			foreach (TrinketSlotState slot in slots)
			{
				slot.RuntimeState.ClearCombatState();
			}
		}
	}

	public static void ClearAllRuntimeState()
	{
		_slotsByPlayer.Clear();
		_swallowedByPlayer.Clear();
	}

	public static void ResetForNewRun(IRunState runState)
	{
		_slotsByPlayer.Clear();
		_swallowedByPlayer.Clear();
		if (IsaacPlugin.modSave != null)
		{
			IsaacPlugin.modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
			IsaacPlugin.modSave.EquippedTrinkets.Clear();
			IsaacPlugin.modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
			IsaacPlugin.modSave.SwallowedTrinkets.Clear();
			foreach (Player player in runState.Players)
			{
				IsaacPlugin.modSave.EquippedTrinkets[player.NetId] = new List<SerializableTrinketSlot>();
				IsaacPlugin.modSave.SwallowedTrinkets[player.NetId] = new List<SerializableTrinketSlot>();
				TrinketChanged?.Invoke(player, false);
			}
		}
		Log.Info("[IsaacPlugin.Trinkets] Reset trinket state for new run.");
	}

	public static void RestoreFromSave(IRunState? runState, bool forceRehydrate = false)
	{
		if (runState == null)
		{
			return;
		}
		TrinketRegistry.RegisterBuiltInTrinkets();
		IsaacPlugin.modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		IsaacPlugin.modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();

		int maxSlots = Math.Max(1, DefaultMaxSlots);
		foreach (Player player in runState.Players)
		{
			if (!forceRehydrate && _slotsByPlayer.ContainsKey(player.NetId))
			{
				continue;
			}

			_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? previousSlots);
			_swallowedByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? previousSwallowed);

			List<TrinketSlotState> restored = new List<TrinketSlotState>();
			if (IsaacPlugin.modSave.EquippedTrinkets.TryGetValue(player.NetId, out List<SerializableTrinketSlot>? savedSlots) && savedSlots != null)
			{
				RestoreSlotList(player, savedSlots, previousSlots, restored, maxSlots);
			}

			List<TrinketSlotState> restoredSwallowed = new List<TrinketSlotState>();
			if (IsaacPlugin.modSave.SwallowedTrinkets.TryGetValue(player.NetId, out List<SerializableTrinketSlot>? savedSwallowed) && savedSwallowed != null)
			{
				RestoreSlotList(player, savedSwallowed, previousSwallowed, restoredSwallowed, int.MaxValue);
			}

			_slotsByPlayer[player.NetId] = restored;
			_swallowedByPlayer[player.NetId] = restoredSwallowed;
			SyncPlayerToSave(player);
			Log.Info($"[IsaacPlugin.Trinkets] Restored {restored.Count} equipped and {restoredSwallowed.Count} swallowed trinket(s) for player {player.NetId} (force={forceRehydrate}).");
			TrinketChanged?.Invoke(player, false);
		}
	}

	private static void RestoreSlotList(
		Player player,
		List<SerializableTrinketSlot> savedSlots,
		List<TrinketSlotState>? previousSlots,
		List<TrinketSlotState> destination,
		int maxCount)
	{
		for (int i = 0; i < savedSlots.Count; i++)
		{
			SerializableTrinketSlot saved = savedSlots[i];
			if (destination.Count >= maxCount)
			{
				break;
			}
			if (!TrinketRegistry.TryGet(saved.TrinketId, out TrinketDefinition? def) || def == null || !def.IsEnabled)
			{
				Log.Warn($"[IsaacPlugin.Trinkets] Saved trinket '{saved.TrinketId}' for player {player.NetId} is missing or disabled; skipping safely.");
				continue;
			}
			bool golden = saved.IsGolden && def.SupportsGolden;
			TrinketRuntimeState state = new TrinketRuntimeState(golden, saved.Counters);
			TrinketSlotState? prev = previousSlots?.FirstOrDefault((TrinketSlotState s) => s.Definition.Id == def.Id && s.RuntimeState.IsGolden == golden);
			if (prev != null)
			{
				state.CopyCombatStateFrom(prev.RuntimeState);
				destination.Add(new TrinketSlotState(def, prev.Effect, state));
			}
			else
			{
				destination.Add(new TrinketSlotState(def, def.EffectFactory(), state));
			}
		}
	}

	public static void SyncAllToSave()
	{
		if (IsaacPlugin.modSave == null)
		{
			return;
		}
		IsaacPlugin.modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		foreach (KeyValuePair<ulong, List<TrinketSlotState>> kv in _slotsByPlayer)
		{
			IsaacPlugin.modSave.EquippedTrinkets[kv.Key] = kv.Value.Select((TrinketSlotState s) => s.ToSerializable()).ToList();
		}
		IsaacPlugin.modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		foreach (KeyValuePair<ulong, List<TrinketSlotState>> kv in _swallowedByPlayer)
		{
			IsaacPlugin.modSave.SwallowedTrinkets[kv.Key] = kv.Value.Select((TrinketSlotState s) => s.ToSerializable()).ToList();
		}
	}

	public static int GetTotalLuckBonus(Player player)
	{
		int sum = 0;
		foreach (TrinketSlotState slot in GetAllActiveTrinkets(player))
		{
			try
			{
				sum += slot.Effect.GetLuckBonus(player, slot.RuntimeState);
			}
			catch (Exception ex)
			{
				Log.Error($"[IsaacPlugin.Trinkets] GetLuckBonus failed for '{slot.Definition.Id}': {ex}");
			}
		}
		return sum;
	}

	private static List<TrinketSlotState> GetOrCreateSlotList(ulong playerNetId)
	{
		if (!_slotsByPlayer.TryGetValue(playerNetId, out List<TrinketSlotState>? list))
		{
			list = new List<TrinketSlotState>();
			_slotsByPlayer[playerNetId] = list;
		}
		return list;
	}

	private static List<TrinketSlotState> GetOrCreateSwallowedList(ulong playerNetId)
	{
		if (!_swallowedByPlayer.TryGetValue(playerNetId, out List<TrinketSlotState>? list))
		{
			list = new List<TrinketSlotState>();
			_swallowedByPlayer[playerNetId] = list;
		}
		return list;
	}

	private static void SyncPlayerToSave(Player player)
	{
		if (IsaacPlugin.modSave == null)
		{
			return;
		}
		IsaacPlugin.modSave.EquippedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		if (_slotsByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? slots))
		{
			IsaacPlugin.modSave.EquippedTrinkets[player.NetId] = slots.Select((TrinketSlotState s) => s.ToSerializable()).ToList();
		}
		else
		{
			IsaacPlugin.modSave.EquippedTrinkets[player.NetId] = new List<SerializableTrinketSlot>();
		}
		IsaacPlugin.modSave.SwallowedTrinkets ??= new Dictionary<ulong, List<SerializableTrinketSlot>>();
		if (_swallowedByPlayer.TryGetValue(player.NetId, out List<TrinketSlotState>? swallowed))
		{
			IsaacPlugin.modSave.SwallowedTrinkets[player.NetId] = swallowed.Select((TrinketSlotState s) => s.ToSerializable()).ToList();
		}
		else
		{
			IsaacPlugin.modSave.SwallowedTrinkets[player.NetId] = new List<SerializableTrinketSlot>();
		}
	}

	private static void InvokeUnequipSafely(Player player, TrinketSlotState slot)
	{
		try
		{
			slot.Effect.OnUnequip(player, slot.RuntimeState);
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin.Trinkets] OnUnequip failed for '{slot.Definition.Id}': {ex}");
		}
	}
}
