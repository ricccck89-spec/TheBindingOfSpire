using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Powers;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Hides enemy intents while any active player has <see cref="PillAmnesiaPower"/>.
/// </summary>
public static class PillAmnesiaIntentPatch
{
	public static bool IsAmnesiaActive()
	{
		if (CombatManager.Instance == null || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		ICombatState? combatState = CombatManager.Instance.DebugOnlyGetState();
		if (combatState == null)
		{
			return false;
		}
		foreach (Player player in combatState.Players)
		{
			if (player.Creature.IsAlive && player.Creature.GetPowerAmount<PillAmnesiaPower>() > 0)
			{
				return true;
			}
		}
		return false;
	}

	public static void RefreshAllEnemyIntentVisibility()
	{
		if (TestMode.IsOn || NCombatRoom.Instance == null)
		{
			return;
		}
		ICombatState? combatState = CombatManager.Instance?.DebugOnlyGetState();
		if (combatState == null)
		{
			return;
		}
		bool hidden = IsAmnesiaActive();
		foreach (Creature enemy in combatState.Enemies)
		{
			if (enemy == null || !enemy.IsAlive)
			{
				continue;
			}
			NCreature? node = NCombatRoom.Instance.GetCreatureNode(enemy);
			if (node?.IntentContainer != null && GodotObject.IsInstanceValid(node.IntentContainer))
			{
				node.IntentContainer.Visible = !hidden;
				if (!hidden)
				{
					node.IntentContainer.Modulate = Colors.White;
				}
			}
		}
	}

	[HarmonyPatch(typeof(NCreature), nameof(NCreature.UpdateIntent), new[] { typeof(IEnumerable<Creature>) })]
	private static class UpdateIntentPatch
	{
		private static void Postfix(NCreature __instance)
		{
			if (TestMode.IsOff && __instance.Entity?.Side == CombatSide.Enemy && __instance.IntentContainer != null)
			{
				__instance.IntentContainer.Visible = !IsAmnesiaActive();
			}
		}
	}

	[HarmonyPatch(typeof(NCreature), "RevealIntents")]
	private static class RevealIntentsPatch
	{
		private static void Postfix(NCreature __instance)
		{
			if (TestMode.IsOff && __instance.Entity?.Side == CombatSide.Enemy && __instance.IntentContainer != null)
			{
				__instance.IntentContainer.Visible = !IsAmnesiaActive();
			}
		}
	}
}
