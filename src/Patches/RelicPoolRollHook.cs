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

public class RelicPoolRollHook
{
	private static bool _sacredOrbRerolling;

	private static bool TryInterceptRelicPull(Player player, ref RelicRarity rarity, ref RelicModel __result)
	{
		if (!_sacredOrbRerolling
			&& rarity == RelicRarity.Common
			&& player.Relics.OfType<SacredOrb>().FirstOrDefault() is { } sacredOrb)
		{
			_sacredOrbRerolling = true;
			try
			{
				rarity = player.PlayerRng.Rewards.NextInt(0, 4) == 0 ? RelicRarity.Rare : RelicRarity.Uncommon;
				sacredOrb.Flash();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.50f, 1.15f, 120);
			}
			finally
			{
				_sacredOrbRerolling = false;
			}
		}

		return true;
	}

	[HarmonyPatch(typeof(RelicFactory), "PullNextRelicFromBack", new[]
	{
		typeof(Player),
		typeof(RelicRarity),
		typeof(Func<RelicModel, bool>)
	})]
	public static class PatchPullNextRelicFromBack
	{
		public static bool Prefix(Player player, ref RelicRarity rarity, Func<RelicModel, bool> filter, ref RelicModel __result)
		{
			return TryInterceptRelicPull(player, ref rarity, ref __result);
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
		public static bool Prefix(Player player, ref RelicRarity rarity, Func<RelicModel, bool> filter, ref RelicModel __result)
		{
			return TryInterceptRelicPull(player, ref rarity, ref __result);
		}
	}
}
