using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Hooks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Run-level AbstractModel bridge for all 12 transformation sets.
/// Subscribed via ModHelper.SubscribeForRunStateHooks (zero fragile async-state-machine reflection).
/// </summary>
public sealed class SuitRunHookBridge : AbstractModel, ISoulShieldGainListener
{
	public override bool ShouldReceiveCombatHooks => false;

	public override async Task BeforeCombatStart()
	{
		ICombatState? combatState = CombatManager.Instance?.DebugOnlyGetState();
		if (combatState == null)
		{
			return;
		}

		foreach (Player player in combatState.Players)
		{
			if (player.IsActiveForHooks && !player.Creature.IsDead)
			{
				await SuitEffectHandler.OnBeforeCombatStartAsync(player, combatState);
			}
		}
	}

	public override async Task AfterCreatureAddedToCombat(Creature creature)
	{
		await SuitEffectHandler.OnCreatureAddedToCombatAsync(creature);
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
				await SuitEffectHandler.OnCombatVictoryAsync(player, room);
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
				await SuitEffectHandler.OnCombatEndAsync(player);
			}
		}
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		Player? player = target?.Player;
		if (player != null && player.IsActiveForHooks)
		{
			await SuitEffectHandler.OnPlayerDamagedAsync(player, target!.CombatState, choiceContext, result, props, dealer, cardSource);
		}
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? source,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented || creature == null || creature.Side != CombatSide.Enemy)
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
				await SuitEffectHandler.OnEnemyKilledAsync(player, creature.CombatState);
			}
		}
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		Player? player = creature?.Player;
		if (player != null && player.IsActiveForHooks)
		{
			await SuitEffectHandler.OnCurrentHpChangedAsync(player, delta);
		}
	}

	public override async Task AfterItemPurchased(Player player, MerchantEntry itemPurchased, int goldSpent)
	{
		if (player != null && player.IsActiveForHooks)
		{
			await SuitEffectHandler.OnItemPurchasedAsync(player, itemPurchased, goldSpent);
		}
	}

	public override async Task AfterPotionUsed(PotionModel potion, Creature? target)
	{
		Player? player = potion?.Owner;
		if (player != null && player.IsActiveForHooks)
		{
			await SuitEffectHandler.OnPotionUsedAsync(player, potion!);
		}
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		Player? player = dealer?.Player;
		if (player == null || !player.IsActiveForHooks)
		{
			return 1m;
		}

		return SuitEffectHandler.ModifyDamageMultiplicative(player, target, amount, props, dealer, cardSource);
	}

	public override decimal ModifyHpLostAfterOsty(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		Player? player = target?.Player;
		if (player == null || !player.IsActiveForHooks)
		{
			return amount;
		}

		return SuitEffectHandler.ModifyHpLostAfterOsty(player, target!, amount, props, dealer, cardSource);
	}

	public int BeforeGainSoulHeart(Player player, int amount)
	{
		if (player == null || !player.IsActiveForHooks)
		{
			return amount;
		}

		return SuitEffectHandler.OnBeforeGainSoulHeart(player, amount);
	}
}

/// <summary>
/// Combat-only AbstractModel bridge for all 12 transformation sets.
/// </summary>
public sealed class SuitCombatHookBridge : AbstractModel
{
	public override bool ShouldReceiveCombatHooks => true;

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		ICombatState? combatState = player?.Creature?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await SuitEffectHandler.OnTurnStartAsync(player, combatState, choiceContext);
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
				await SuitEffectHandler.OnTurnEndAsync(player, combatState, choiceContext);
			}
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		Player? player = cardPlay?.Card?.Owner;
		ICombatState? combatState = player?.Creature?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await SuitEffectHandler.OnCardPlayedAsync(player, combatState, choiceContext, cardPlay!);
		}
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		Player? player = dealer?.Player;
		ICombatState? combatState = dealer?.CombatState;
		if (player != null && player.IsActiveForHooks && combatState != null)
		{
			await SuitEffectHandler.OnDamageGivenAsync(player, combatState, choiceContext, dealer, result, props, target, cardSource);
		}
	}
}

public static class SuitHookRegistrar
{
	private static bool _subscribed;

	public static void EnsureSubscribed()
	{
		if (_subscribed)
		{
			return;
		}
		_subscribed = true;

		ModHelper.SubscribeForRunStateHooks("IsaacPlugin.Suits.Run", (RunState _) =>
		{
			AbstractModel? model = ModelDb.GetByIdOrNull<AbstractModel>(ModelDb.GetId<SuitRunHookBridge>());
			return model != null ? new AbstractModel[] { model } : Array.Empty<AbstractModel>();
		});

		ModHelper.SubscribeForCombatStateHooks("IsaacPlugin.Suits.Combat", (CombatState _) =>
		{
			AbstractModel? model = ModelDb.GetByIdOrNull<AbstractModel>(ModelDb.GetId<SuitCombatHookBridge>());
			return model != null ? new AbstractModel[] { model } : Array.Empty<AbstractModel>();
		});

		Log.Info("[IsaacPlugin.Suits] Subscribed RunState and CombatState hook bridges for 12 transformation sets.");
	}
}
