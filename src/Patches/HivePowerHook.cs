using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.Monsters;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Patches;

public class HivePowerHook
{
	[HarmonyPatch]
	public static class PatchAfterDamageReceived
	{
		private static MethodBase? TargetMethod()
		{
			foreach (Type nestedType in typeof(PersonalHivePower).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (!nestedType.Name.Contains("AfterDamageReceived"))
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
			int insertIndex = -1;

			for (int index = 0; index < code.Count; index++)
			{
				if (code[index].opcode == OpCodes.Isinst
					&& code[index].operand as Type == typeof(Osty)
					&& index > 1
					&& code[index - 1].opcode == OpCodes.Callvirt
					&& (code[index - 1].operand as MethodInfo)?.Name == "get_Monster")
				{
					insertIndex = index - 2;
					break;
				}
			}

			if (insertIndex != -1)
			{
				Label skipRedirectLabel = generator.DefineLabel();
				CodeInstruction labelTarget = new(OpCodes.Nop);
				labelTarget.labels.Add(skipRedirectLabel);

				CodeInstruction loadTargetField = code[insertIndex];
				MethodInfo? getPetOwner = typeof(Creature).GetProperty(nameof(Creature.PetOwner))?.GetGetMethod();
				MethodInfo? getOwnerCreature = typeof(Player).GetProperty(nameof(Player.Creature))?.GetGetMethod();

				List<CodeInstruction> redirectPetToOwner =
				[
					new CodeInstruction(OpCodes.Ldarg_0),
					new CodeInstruction(loadTargetField.opcode, loadTargetField.operand),
					new CodeInstruction(OpCodes.Callvirt, getPetOwner),
					new CodeInstruction(OpCodes.Brfalse_S, skipRedirectLabel),
					new CodeInstruction(OpCodes.Ldarg_0),
					new CodeInstruction(OpCodes.Ldarg_0),
					new CodeInstruction(loadTargetField.opcode, loadTargetField.operand),
					new CodeInstruction(OpCodes.Callvirt, getPetOwner),
					new CodeInstruction(OpCodes.Callvirt, getOwnerCreature),
					new CodeInstruction(OpCodes.Stfld, loadTargetField.operand),
					labelTarget
				];

				code.InsertRange(insertIndex, redirectPetToOwner);
			}

			return code;
		}
	}
}
