using System;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// 专属拦截 Chaos（混沌）遗物的安全跨池跃迁：
/// 仅对持有 Chaos 的玩家生效，绝不修改全队共享遗物袋，严格排除 Starter/Ancient 与剧情神器，
/// 并完全依赖 player.PlayerRng.Rewards 保持联机确定性同步。
/// </summary>
public static class ChaosRelicPoolHook
{
	private static bool _isChaosRolling;

	private static bool TryInterceptChaosPull(Player player, RelicRarity rarity, Func<RelicModel, bool>? filter, ref RelicModel __result)
	{
		if (_isChaosRolling || player == null)
		{
			return true;
		}

		if (rarity is RelicRarity.None or RelicRarity.Starter or RelicRarity.Ancient)
		{
			return true;
		}

		Chaos? chaosRelic = player.Relics.OfType<Chaos>().FirstOrDefault();
		if (chaosRelic == null)
		{
			return true;
		}

		_isChaosRolling = true;
		try
		{
			if (player.PlayerRng.Rewards.NextInt(0, 100) >= Chaos.ChaosWarpChancePercent)
			{
				return true;
			}

			RelicModel? warped = Chaos.PickSafeChaosRelic(player, filter);
			if (warped == null)
			{
				return true;
			}

			chaosRelic.Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_D6_ROLL, 0.45f, 1.12f, 120);
			__result = warped;
			return false;
		}
		finally
		{
			_isChaosRolling = false;
		}
	}

	[HarmonyPatch(typeof(RelicFactory), "PullNextRelicFromBack", new[]
	{
		typeof(Player),
		typeof(RelicRarity),
		typeof(Func<RelicModel, bool>)
	})]
	public static class PatchPullNextRelicFromBack
	{
		[HarmonyPriority(Priority.Low)]
		public static bool Prefix(Player player, RelicRarity rarity, Func<RelicModel, bool> filter, ref RelicModel __result)
		{
			return TryInterceptChaosPull(player, rarity, filter, ref __result);
		}
	}

	[HarmonyPatch(typeof(RelicFactory), "PullNextRelicFromFront", new[]
	{
		typeof(Player),
		typeof(RelicRarity),
		typeof(Func<RelicModel, bool>)
	})]
	public static class PatchPullNextRelicFromFront
	{
		[HarmonyPriority(Priority.Low)]
		public static bool Prefix(Player player, RelicRarity rarity, Func<RelicModel, bool> filter, ref RelicModel __result)
		{
			return TryInterceptChaosPull(player, rarity, filter, ref __result);
		}
	}
}
