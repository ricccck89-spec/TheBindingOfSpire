using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using BindingOfTheSpire.Pets;

namespace BindingOfTheSpire.Patches;

internal static class EnragedPuppyTargetingHooks
{
	private static readonly AccessTools.FieldRef<NTargetManager, TargetType> ValidTargetRef =
		AccessTools.FieldRefAccess<NTargetManager, TargetType>("_validTargetsType");

	private static bool IsRampaging(Creature? entity) =>
		entity is { IsDead: false, Monster: BloodPuppyPet { CurrentStage: >= 2 } };

	[HarmonyPatch(typeof(AttackCommand), "GetPossibleTargets")]
	private static class IncludeRampagingInAoe
	{
		private static void Postfix(AttackCommand __instance, ref IReadOnlyList<Creature> __result)
		{
			if (__instance.Attacker is not { IsPlayer: true } source || __instance.IsSingleTargeted)
			{
				return;
			}

			Creature[] extras = source.CombatState.Creatures
				.Where(c => c.PetOwner == source.Player && c.IsAlive && IsRampaging(c))
				.ToArray();
			if (extras.Length > 0)
			{
				__result = [.. __result, .. extras];
			}
		}
	}

	[HarmonyPatch(typeof(NTargetManager), "AllowedToTargetCreature")]
	private static class PermitCursorTargeting
	{
		private static bool Prefix(NTargetManager __instance, Creature creature, ref bool __result)
		{
			if (!IsRampaging(creature) || ValidTargetRef(__instance) != TargetType.AnyEnemy)
			{
				return true;
			}

			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Creature), "get_IsHittable")]
	private static class MarkRampagingHittable
	{
		private static bool Prefix(Creature __instance, ref bool __result)
		{
			if (!IsRampaging(__instance))
			{
				return true;
			}

			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(CardModel), "IsValidTarget")]
	private static class AllowEnemyCardsOnRampaging
	{
		private static void Postfix(CardModel __instance, Creature? target, ref bool __result)
		{
			if (!__result && __instance.TargetType == TargetType.AnyEnemy && IsRampaging(target))
			{
				__result = true;
			}
		}
	}

	[HarmonyPatch(typeof(PotionModel), "IsValidTarget")]
	private static class AllowEnemyPotionsOnRampaging
	{
		private static void Postfix(PotionModel __instance, Creature? target, ref bool __result)
		{
			if (!__result && __instance.TargetType == TargetType.AnyEnemy && IsRampaging(target))
			{
				__result = true;
			}
		}
	}

	private static readonly System.Reflection.MethodInfo? HoveredNodeGetter =
		AccessTools.PropertyGetter(typeof(NTargetManager), "HoveredNode");

	[HarmonyPatch(typeof(NMouseCardPlay), "IsCardInCancelZone")]
	private static class PreventCancelOverRampaging
	{
		private static bool Prefix(ref bool __result)
		{
			try
			{
				if (HoveredNodeGetter?.Invoke(NTargetManager.Instance, null) is NCreature hovered && IsRampaging(hovered.Entity))
				{
					__result = false;
					return false;
				}
			}
			catch
			{
			}

			return true;
		}
	}
}
