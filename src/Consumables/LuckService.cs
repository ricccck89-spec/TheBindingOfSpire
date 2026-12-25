using System;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Reserved Luck attribute and probability evaluation service for future Isaac items.
/// Keeps luck isolated inside mod run save data without modifying vanilla player stats.
/// </summary>
public static class LuckService
{
	public static float GetLuck(Player player)
	{
		return player == null ? 0f : GetLuck(player.NetId);
	}

	public static float GetLuck(ulong playerNetId)
	{
		ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(playerNetId, createIfMissing: false);
		return data?.Luck ?? 0f;
	}

	public static void SetLuck(Player player, float value)
	{
		if (player == null)
		{
			return;
		}
		ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(player.NetId);
		data.Luck = value;
		IsaacPlugin.BroadcastRunStateIfHost();
	}

	public static void AddLuck(Player player, float delta)
	{
		if (player == null)
		{
			return;
		}
		ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(player.NetId);
		data.Luck += delta;
		IsaacPlugin.BroadcastRunStateIfHost();
	}

	public static float ComputeChance(float baseChance, float luck, float luckScale, float minChance = 0f, float maxChance = 1f)
	{
		float lo = Math.Clamp(minChance, 0f, 1f);
		float hi = Math.Clamp(Math.Max(lo, maxChance), 0f, 1f);
		float raw = baseChance + luck * luckScale;
		return Math.Clamp(raw, lo, hi);
	}

	public static bool EvaluateChance(Player player, Rng rng, float baseChance, float luckScale, float minChance = 0f, float maxChance = 1f)
	{
		float chance = ComputeChance(baseChance, GetLuck(player), luckScale, minChance, maxChance);
		return rng.NextFloat() < chance;
	}
}
