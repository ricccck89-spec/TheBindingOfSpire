using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Patches;

internal static class FriendlyMonsterAttackHook
{
	private static readonly FieldInfo? SourceTypeField =
		AccessTools.Field(typeof(AttackCommand), "_sourceType");

	private static readonly object? CardSourceValue =
		SourceTypeField != null ? Enum.ToObject(SourceTypeField.FieldType, 1) : null;

	[HarmonyPatch(typeof(AttackCommand), "FromMonster")]
	private static class FromMonsterPostfix
	{
		private static void Postfix(AttackCommand __instance, MonsterModel monster)
		{
			if (monster.Creature?.Side == CombatSide.Player && SourceTypeField != null && CardSourceValue != null)
			{
				SourceTypeField.SetValue(__instance, CardSourceValue);
			}
		}
	}
}
