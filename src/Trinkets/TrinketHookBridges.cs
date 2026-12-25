using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Run-level AbstractModel bridge subscribed via ModHelper.SubscribeForRunStateHooks.
/// IMPORTANT: Only overrides hooks dispatched by RunState.IterateHookListeners to prevent double-firing.
/// </summary>
public sealed class TrinketRunHookBridge : AbstractModel
{
	public override bool ShouldReceiveCombatHooks => false;

	public override async Task BeforeCombatStart()
	{
		if (RunManager.Instance?.NetService?.Type == NetGameType.Client && !IsaacPlugin.HasReceivedInitialSnapshot)
		{
			await IsaacPlugin.WaitForInitialSnapshotAsync(3000);
		}
		ICombatState? combatState = CombatManager.Instance?.DebugOnlyGetState();
		if (combatState == null)
		{
			return;
		}
		foreach (Player player in combatState.Players)
		{
			if (player.IsActiveForHooks && !player.Creature.IsDead)
			{
				await TrinketEffectHandler.OnBattleStart(player, combatState);
			}
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		IRunState? runState = room.CombatState?.RunState;
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (player.IsActiveForHooks && !player.Creature.IsDead)
			{
				await TrinketEffectHandler.OnBattleVictory(player, room);
			}
		}
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		IRunState? runState = room.CombatState?.RunState;
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (player.IsActiveForHooks)
			{
				await TrinketEffectHandler.OnBattleEnd(player, room);
			}
		}
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		Player? player = target?.Player;
		if (player != null && player.IsActiveForHooks)
		{
			await TrinketEffectHandler.OnPlayerDamaged(player, target!.CombatState, choiceContext, result, props, dealer, cardSource);
		}
	}

	public override async Task AfterDeath(PlayerChoiceContext choiceContext, Creature creature, CardModel? source, bool wasRemovalPrevented, float deathAnimLength)
	{
		if (creature == null || creature.Side != CombatSide.Enemy)
		{
			return;
		}
		IReadOnlyList<Player>? players = creature.CombatState?.Players ?? RunManager.Instance?.DebugOnlyGetState()?.Players;
		if (players == null)
		{
			return;
		}
		foreach (Player player in players)
		{
			if (player.IsActiveForHooks && !player.Creature.IsDead)
			{
				await TrinketEffectHandler.OnEnemyKilled(player, creature.CombatState, choiceContext, creature, source);
			}
		}
	}

	public override async Task AfterGoldGained(Player player)
	{
		if (player != null && player.IsActiveForHooks)
		{
			await TrinketEffectHandler.OnGoldGained(player);
		}
	}

	public override decimal ModifyGoldGained(Player player, decimal amount)
	{
		if (player == null || !player.IsActiveForHooks)
		{
			return amount;
		}
		return TrinketEffectHandler.ModifyGoldGained(player, amount);
	}

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		Player? player = dealer?.Player;
		if (player == null || !player.IsActiveForHooks)
		{
			return 0m;
		}
		return TrinketEffectHandler.ModifyDamageAdditive(player, target, amount, props, dealer, cardSource, cardPlay);
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		Player? player = dealer?.Player;
		if (player == null || !player.IsActiveForHooks)
		{
			return 1m;
		}
		return TrinketEffectHandler.ModifyDamageMultiplicative(player, target, amount, props, dealer, cardSource, cardPlay);
	}

	public override async Task AfterPotionProcured(PotionModel potion)
	{
		Player? player = potion?.Owner;
		if (player != null && player.IsActiveForHooks)
		{
			await TrinketEffectHandler.OnPotionProcured(player, potion!);
		}
	}

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (player.IsActiveForHooks)
			{
				await TrinketEffectHandler.OnRoomEntered(player, room);
			}
		}
	}

	public override async Task AfterActEntered()
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (player.IsActiveForHooks)
			{
				await TrinketEffectHandler.OnActEntered(player);
			}
		}
	}
}

/// <summary>
/// Combat-only AbstractModel bridge subscribed via ModHelper.SubscribeForCombatStateHooks.
/// IMPORTANT: Only overrides hooks dispatched exclusively by CombatState.IterateHookListeners.
/// </summary>
public sealed class TrinketCombatHookBridge : AbstractModel
{
	public override bool ShouldReceiveCombatHooks => true;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		ICombatState? combatState = player?.Creature?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await TrinketEffectHandler.OnTurnStart(player, combatState, choiceContext);
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player)
		{
			return;
		}
		foreach (Creature participant in participants)
		{
			Player? player = participant.Player;
			ICombatState? combatState = participant.CombatState;
			if (player != null && player.IsActiveForHooks && !participant.IsDead && combatState != null)
			{
				await TrinketEffectHandler.OnTurnEnd(player, combatState, choiceContext);
			}
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		Player? player = cardPlay?.Card?.Owner;
		ICombatState? combatState = player?.Creature?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await TrinketEffectHandler.OnCardPlayed(player, combatState, choiceContext, cardPlay!);
		}
	}

	public override async Task AfterDamageGiven(PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource)
	{
		Player? player = dealer?.Player;
		ICombatState? combatState = dealer?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await TrinketEffectHandler.OnDamageGiven(player, combatState, choiceContext, dealer, result, props, target, cardSource);
		}
	}
}

public static class TrinketHookRegistrar
{
	private static bool _subscribed;

	public static void EnsureSubscribed()
	{
		if (_subscribed)
		{
			return;
		}
		_subscribed = true;

		ModHelper.SubscribeForRunStateHooks("IsaacPlugin.Trinkets.Run", (RunState _) =>
		{
			AbstractModel? model = ModelDb.GetByIdOrNull<AbstractModel>(ModelDb.GetId<TrinketRunHookBridge>());
			return model != null ? new AbstractModel[] { model } : System.Array.Empty<AbstractModel>();
		});

		ModHelper.SubscribeForCombatStateHooks("IsaacPlugin.Trinkets.Combat", (CombatState _) =>
		{
			AbstractModel? model = ModelDb.GetByIdOrNull<AbstractModel>(ModelDb.GetId<TrinketCombatHookBridge>());
			return model != null ? new AbstractModel[] { model } : System.Array.Empty<AbstractModel>();
		});

		Log.Info("[IsaacPlugin.Trinkets] Subscribed RunState and CombatState hook bridges.");
	}
}
