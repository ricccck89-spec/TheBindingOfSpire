using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MonsterPaelsLegion = MegaCrit.Sts2.Core.Models.Monsters.PaelsLegion;
using RelicPaelsLegion = MegaCrit.Sts2.Core.Models.Relics.PaelsLegion;

namespace BindingOfTheSpire.Patches;

public class LegionCompanionHook
{
	[HarmonyPatch]
	public static class PatchAfterSideTurnStart
	{
		private static MethodBase? TargetMethod()
		{
			foreach (Type nestedType in typeof(RelicPaelsLegion).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (!nestedType.Name.Contains("AfterSideTurnStart"))
				{
					continue;
				}

				MethodInfo? moveNext = nestedType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
				if (moveNext != null)
				{
					return moveNext;
				}
			}

			return null;
		}

		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			List<CodeInstruction> code = [.. instructions];
			int replaceStartIndex = -1;

			for (int index = 0; index < code.Count; index++)
			{
				if (code[index].opcode == OpCodes.Castclass)
				{
					replaceStartIndex = index - 4;
					break;
				}
			}

			if (replaceStartIndex != -1)
			{
				MethodInfo insertHelper = AccessTools.Method(typeof(PatchAfterSideTurnStart), nameof(Insert), [typeof(RelicPaelsLegion)]);
				code.RemoveRange(replaceStartIndex, 5);
				code.Insert(replaceStartIndex, new CodeInstruction(OpCodes.Call, insertHelper));
			}

			return code;
		}

		public static MonsterPaelsLegion Insert(RelicPaelsLegion relic)
		{
			MonsterPaelsLegion? legionMonster = relic.Owner.PlayerCombatState?.GetPet<MonsterPaelsLegion>()?.Monster as MonsterPaelsLegion;
			if (legionMonster == null)
			{
				Log.Info("[LegionCompanionHook] monster is null");
				legionMonster = (MonsterPaelsLegion)ModelDb.Monster<MonsterPaelsLegion>().ToMutable();
			}

			Creature? backingCreature = AccessTools.Field(typeof(MonsterModel), "_creature").GetValue(legionMonster) as Creature;
			if (backingCreature == null)
			{
				_ = new Creature(legionMonster, CombatSide.Player, null);
			}

			return legionMonster;
		}
	}
}
