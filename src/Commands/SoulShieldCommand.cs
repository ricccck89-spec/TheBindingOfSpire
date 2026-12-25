using System;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Hooks;

namespace BindingOfTheSpire.Commands;

public static class SoulShieldCommand
{
	public static Task GainSoulHeart(Player player, int amount)
	{
		IsaacPlugin.modSave.SoulHeart.TryGetValue(player.NetId, out int currentAmount);

		foreach (AbstractModel listener in player.RunState.IterateHookListeners(player.Creature.CombatState))
		{
			if (listener is ISoulShieldGainListener beforeGainSoulHeart)
			{
				amount = beforeGainSoulHeart.BeforeGainSoulHeart(player, amount);
			}
		}

		currentAmount += amount;
		IsaacPlugin.modSave.SoulHeart[player.NetId] = currentAmount;

		Action<int, int>? currentHpChanged = AccessTools.FieldRefAccess<Creature, Action<int, int>>(player.Creature, "CurrentHpChanged");
		currentHpChanged?.Invoke(player.Creature.CurrentHp, player.Creature.CurrentHp);

		Log.Info($"Player {player.NetId} gained {amount} soul heart.");
		foreach ((ulong netId, int soulHearts) in IsaacPlugin.modSave.SoulHeart)
		{
			Log.Info($"Player {netId} soul heart: {soulHearts}");
		}

		return Task.CompletedTask;
	}
}
