using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Utils;

/// <summary>
/// Keeps <see cref="RewardsSet"/> mutations lockstep-identical across Host and all Clients
/// without ever removing entries from <see cref="RewardsSet.Rewards"/> (which would shift
/// <c>List.IndexOf</c> indices sent in <c>RewardSelectedMessage</c> and cause Choice ID desyncs).
/// </summary>
internal static class RewardSyncHelper
{
	private static readonly MethodInfo? GetRewardStateForPlayerMethod =
		AccessTools.Method(typeof(RewardsSetSynchronizer), "GetRewardStateForPlayer", new Type[] { typeof(Player) });

	private static readonly MethodInfo? CompleteRewardsSetIfNecessaryMethod =
		AccessTools.Method(typeof(RewardsSetSynchronizer), "CompleteRewardsSetIfNecessary");

	private static FieldInfo? _rewardsStackField;
	private static FieldInfo? _setField;
	private static PropertyInfo? _successfullySelectedSetterProp;

	public static bool TryGetTopRewardsSet(Player? player, out RewardsSet? rewardsSet, out object? setState)
	{
		rewardsSet = null;
		setState = null;
		if (player == null)
		{
			return false;
		}
		try
		{
			RewardsSetSynchronizer? sync = RunManager.Instance?.RewardsSetSynchronizer;
			if (sync == null || GetRewardStateForPlayerMethod == null)
			{
				return false;
			}
			object? playerState = GetRewardStateForPlayerMethod.Invoke(sync, new object[] { player });
			if (playerState == null)
			{
				return false;
			}
			_rewardsStackField ??= AccessTools.Field(playerState.GetType(), "rewardsStack");
			if (_rewardsStackField?.GetValue(playerState) is not IList stack || stack.Count == 0)
			{
				return false;
			}
			object? topState = stack[stack.Count - 1];
			if (topState == null)
			{
				return false;
			}
			_setField ??= AccessTools.Field(topState.GetType(), "set");
			if (_setField?.GetValue(topState) is RewardsSet set)
			{
				rewardsSet = set;
				setState = topState;
				return true;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("[IsaacPlugin] RewardSyncHelper.TryGetTopRewardsSet failed: " + ex.Message);
		}
		return false;
	}

	public static void MarkRewardSelected(Reward reward)
	{
		try
		{
			_successfullySelectedSetterProp ??= AccessTools.Property(typeof(Reward), nameof(Reward.SuccessfullySelected));
			MethodInfo? setter = _successfullySelectedSetterProp?.GetSetMethod(nonPublic: true);
			if (setter != null)
			{
				setter.Invoke(reward, new object[] { true });
			}
			else
			{
				AccessTools.Field(typeof(Reward), "<SuccessfullySelected>k__BackingField")?.SetValue(reward, true);
			}
		}
		catch (Exception ex)
		{
			Log.Warn("[IsaacPlugin] RewardSyncHelper.MarkRewardSelected failed: " + ex.Message);
		}
	}

	public static void CompleteIfNecessary(object? setState)
	{
		if (setState == null)
		{
			return;
		}
		try
		{
			RewardsSetSynchronizer? sync = RunManager.Instance?.RewardsSetSynchronizer;
			if (sync != null && CompleteRewardsSetIfNecessaryMethod != null)
			{
				CompleteRewardsSetIfNecessaryMethod.Invoke(sync, new object[] { setState });
			}
		}
		catch (Exception ex)
		{
			Log.Warn("[IsaacPlugin] RewardSyncHelper.CompleteIfNecessary failed: " + ex.Message);
		}
	}

	/// <summary>
	/// Marks uncollected RelicRewards matching <paramref name="consumedRelicIds"/> as selected on ALL peers
	/// without shifting list indices in <see cref="RewardsSet.Rewards"/>.
	/// </summary>
	public static HashSet<Reward> MarkMatchingRelicRewardsConsumed(Player? player, IReadOnlyList<ModelId> consumedRelicIds)
	{
		HashSet<Reward> marked = new HashSet<Reward>();
		if (player == null || consumedRelicIds.Count == 0)
		{
			return marked;
		}
		if (!TryGetTopRewardsSet(player, out RewardsSet? rewardsSet, out object? setState) || rewardsSet == null)
		{
			return marked;
		}

		foreach (ModelId targetId in consumedRelicIds)
		{
			foreach (Reward reward in rewardsSet.Rewards)
			{
				if (!marked.Contains(reward) && reward is RelicReward relicReward && !relicReward.SuccessfullySelected && relicReward.Relic != null && relicReward.Relic.Id == targetId)
				{
					MarkRewardSelected(relicReward);
					marked.Add(relicReward);
					break;
				}
			}
		}

		if (marked.Count > 0)
		{
			CompleteIfNecessary(setState);
		}
		return marked;
	}

	/// <summary>
	/// Marks all pending rewards in the player's top <see cref="RewardsSet"/> as selected on ALL peers
	/// without removing items from the list.
	/// </summary>
	public static void MarkAllPendingRewardsConsumed(Player? player)
	{
		if (!TryGetTopRewardsSet(player, out RewardsSet? rewardsSet, out object? setState) || rewardsSet == null)
		{
			return;
		}
		bool any = false;
		foreach (Reward reward in rewardsSet.Rewards)
		{
			if (!reward.SuccessfullySelected)
			{
				MarkRewardSelected(reward);
				any = true;
			}
		}
		if (any)
		{
			CompleteIfNecessary(setState);
		}
	}
}
