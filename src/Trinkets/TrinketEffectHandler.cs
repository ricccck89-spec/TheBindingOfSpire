using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Event-driven dispatcher that executes hooks ONLY for currently equipped trinkets,
/// with per-(player, hook) reentrancy guards to prevent recursive trigger loops.
/// </summary>
public static class TrinketEffectHandler
{
	private static readonly HashSet<(ulong PlayerId, string HookName)> _activeDispatches = new HashSet<(ulong, string)>();

	private static async Task DispatchAsync(Player? player, string hookName, Func<TrinketSlotState, Task> callback)
	{
		if (player == null)
		{
			return;
		}
		IReadOnlyList<TrinketSlotState> equipped = TrinketManager.GetAllActiveTrinkets(player);
		if (equipped.Count == 0)
		{
			return;
		}
		var guardKey = (player.NetId, hookName);
		if (!_activeDispatches.Add(guardKey))
		{
			return;
		}
		try
		{
			// Snapshot list in case an effect modifies slots
			TrinketSlotState[] snapshot = new TrinketSlotState[equipped.Count];
			for (int i = 0; i < equipped.Count; i++)
			{
				snapshot[i] = equipped[i];
			}
			foreach (TrinketSlotState slot in snapshot)
			{
				try
				{
					await callback(slot);
				}
				catch (Exception ex)
				{
					Log.Error($"[IsaacPlugin.Trinkets] {hookName} failed for '{slot.Definition.Id}' (player {player.NetId}): {ex}");
				}
			}
		}
		finally
		{
			_activeDispatches.Remove(guardKey);
		}
	}

	private static T DispatchReduce<T>(Player? player, string hookName, T initial, Func<TrinketSlotState, T, T> reducer)
	{
		if (player == null)
		{
			return initial;
		}
		IReadOnlyList<TrinketSlotState> equipped = TrinketManager.GetAllActiveTrinkets(player);
		if (equipped.Count == 0)
		{
			return initial;
		}
		var guardKey = (player.NetId, hookName);
		if (!_activeDispatches.Add(guardKey))
		{
			return initial;
		}
		try
		{
			T acc = initial;
			for (int i = 0; i < equipped.Count; i++)
			{
				TrinketSlotState slot = equipped[i];
				try
				{
					acc = reducer(slot, acc);
				}
				catch (Exception ex)
				{
					Log.Error($"[IsaacPlugin.Trinkets] {hookName} failed for '{slot.Definition.Id}' (player {player.NetId}): {ex}");
				}
			}
			return acc;
		}
		finally
		{
			_activeDispatches.Remove(guardKey);
		}
	}

	public static Task OnBattleStart(Player player, ICombatState combatState) =>
		DispatchAsync(player, nameof(OnBattleStart), (slot) => slot.Effect.OnBattleStart(player, combatState, slot.RuntimeState));

	public static Task OnBattleVictory(Player player, CombatRoom room) =>
		DispatchAsync(player, nameof(OnBattleVictory), (slot) => slot.Effect.OnBattleVictory(player, room, slot.RuntimeState));

	public static async Task OnBattleEnd(Player player, CombatRoom room)
	{
		await DispatchAsync(player, nameof(OnBattleEnd), (slot) => slot.Effect.OnBattleEnd(player, room, slot.RuntimeState));
		foreach (TrinketSlotState slot in TrinketManager.GetAllActiveTrinkets(player))
		{
			slot.RuntimeState.ClearCombatState();
		}
	}

	public static Task OnTurnStart(Player player, ICombatState combatState, PlayerChoiceContext choiceContext) =>
		DispatchAsync(player, nameof(OnTurnStart), (slot) => slot.Effect.OnTurnStart(player, combatState, choiceContext, slot.RuntimeState));

	public static Task OnTurnEnd(Player player, ICombatState combatState, PlayerChoiceContext choiceContext) =>
		DispatchAsync(player, nameof(OnTurnEnd), (slot) => slot.Effect.OnTurnEnd(player, combatState, choiceContext, slot.RuntimeState));

	public static Task OnCardPlayed(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay) =>
		DispatchAsync(player, nameof(OnCardPlayed), (slot) => slot.Effect.OnCardPlayed(player, combatState, choiceContext, cardPlay, slot.RuntimeState));

	public static Task OnDamageGiven(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource) =>
		DispatchAsync(player, nameof(OnDamageGiven), (slot) => slot.Effect.OnDamageGiven(player, combatState, choiceContext, dealer, result, props, target, cardSource, slot.RuntimeState));

	public static Task OnPlayerDamaged(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource) =>
		DispatchAsync(player, nameof(OnPlayerDamaged), (slot) => slot.Effect.OnPlayerDamaged(player, combatState, choiceContext, result, props, dealer, cardSource, slot.RuntimeState));

	public static Task OnEnemyKilled(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, Creature enemy, CardModel? source) =>
		DispatchAsync(player, nameof(OnEnemyKilled), (slot) => slot.Effect.OnEnemyKilled(player, combatState, choiceContext, enemy, source, slot.RuntimeState));

	public static Task OnGoldGained(Player player) =>
		DispatchAsync(player, nameof(OnGoldGained), (slot) => slot.Effect.OnGoldGained(player, slot.RuntimeState));

	public static decimal ModifyGoldGained(Player player, decimal amount) =>
		DispatchReduce(player, nameof(ModifyGoldGained), amount, (slot, cur) => slot.Effect.ModifyGoldGained(player, cur, slot.RuntimeState));

	public static decimal ModifyDamageAdditive(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
		DispatchReduce(player, nameof(ModifyDamageAdditive), 0m, (slot, acc) => acc + slot.Effect.ModifyDamageAdditive(player, target, amount, props, dealer, cardSource, cardPlay, slot.RuntimeState));

	public static decimal ModifyDamageMultiplicative(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay) =>
		DispatchReduce(player, nameof(ModifyDamageMultiplicative), 1m, (slot, acc) => acc * slot.Effect.ModifyDamageMultiplicative(player, target, amount, props, dealer, cardSource, cardPlay, slot.RuntimeState));

	public static Task OnPotionProcured(Player player, PotionModel potion) =>
		DispatchAsync(player, nameof(OnPotionProcured), (slot) => slot.Effect.OnPotionProcured(player, potion, slot.RuntimeState));

	public static Task OnRoomEntered(Player player, AbstractRoom room) =>
		DispatchAsync(player, nameof(OnRoomEntered), (slot) => slot.Effect.OnRoomEntered(player, room, slot.RuntimeState));

	public static Task OnActEntered(Player player) =>
		DispatchAsync(player, nameof(OnActEntered), (slot) => slot.Effect.OnActEntered(player, slot.RuntimeState));
}
