using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;

namespace BindingOfTheSpire.Patches;

internal static class BlockHookNullGuards
{
	[HarmonyPatch(typeof(Hook), "ShouldClearBlock")]
	private static class EnsureCombatStatePresent
	{
		private static void Prefix(ref CombatState combatState)
		{
			if (combatState == null)
			{
				combatState = CombatManager.Instance.DebugOnlyGetState();
			}
		}
	}

	[HarmonyPatch(typeof(Hook), "AfterBlockCleared")]
	private static class EnsureCreatureStateBound
	{
		private static void Prefix(CombatState combatState, Creature creature)
		{
			if (creature.CombatState == null)
			{
				creature.CombatState = combatState;
			}
		}
	}
}
