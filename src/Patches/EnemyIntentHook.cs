using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Patches;

public class EnemyIntentHook
{
	[HarmonyPatch(typeof(AttackIntent), "GetSingleDamage")]
	public static class PatchGetSingleDamage
	{
		public static bool Prefix(AttackIntent __instance, ref int __result, IEnumerable<Creature> targets, Creature owner)
		{
			List<Creature> targetList = targets.ToList();
			if (targetList.Count == 0 || targetList[0].IsPlayer)
			{
				return true;
			}

			decimal damage = __instance.DamageCalc();
			Player? localPlayer = LocalContext.GetMe(owner.CombatState);
			if (localPlayer != null)
			{
				damage = Hook.ModifyDamage(
					localPlayer.RunState,
					localPlayer.Creature.CombatState,
					targetList[0],
					owner,
					damage,
					ValueProp.Move,
					null,
					null,
					ModifyDamageHookType.All,
					CardPreviewMode.None,
					out _);
			}

			__result = Math.Max(0, (int)damage);
			return false;
		}
	}
}
