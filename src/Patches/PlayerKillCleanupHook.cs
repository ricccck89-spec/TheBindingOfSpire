using System;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;

namespace BindingOfTheSpire.Patches;

internal static class PlayerKillCleanupHook
{
	private static readonly AccessTools.FieldRef<Creature, Action<int, int>?> HpChangedEvent =
		AccessTools.FieldRefAccess<Creature, Action<int, int>?>("CurrentHpChanged");

	[HarmonyPatch(typeof(CreatureCmd), "KillWithoutCheckingWinCondition")]
	private static class ResetSoulHeartsOnKill
	{
		private static void Prefix(Creature creature)
		{
			if (!creature.IsPlayer || creature.Player == null)
			{
				return;
			}

			Log.Info($"Clearing soul hearts before lethal resolution for player {creature.Player.NetId}.");
			IsaacPlugin.modSave.SoulHeart[creature.Player.NetId] = 0;
			HpChangedEvent(creature)?.Invoke(0, 0);
		}
	}
}
