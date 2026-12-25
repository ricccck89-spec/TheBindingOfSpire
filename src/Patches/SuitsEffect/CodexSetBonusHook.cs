using System;
using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Logging;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches.SuitsEffect;

public class CodexSetBonusHook
{
	[HarmonyPatch]
	public static class PatchAfterCardPlayed
	{
		private static Type? _stateMachineType;
		private static FieldInfo? _cardPlayField;

		private static Type? FindAfterCardPlayedStateMachine()
		{
			if (_stateMachineType != null)
			{
				return _stateMachineType;
			}

			foreach (Type nestedType in typeof(Hook).GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
			{
				if (nestedType.Name.Contains("<AfterCardPlayed>"))
				{
					_stateMachineType = nestedType;
					_cardPlayField = AccessTools.Field(nestedType, "cardPlay");
					return _stateMachineType;
				}
			}

			return null;
		}

		private static MethodBase? TargetMethod()
		{
			Type? stateMachineType = FindAfterCardPlayedStateMachine();
			if (stateMachineType == null)
			{
				return null;
			}

			Log.Info("Find AfterCardPlayed method.");
			return stateMachineType.GetMethod("MoveNext", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}

		public static void Prefix(object __instance)
		{
			FieldInfo? cardPlayField = _cardPlayField ?? AccessTools.Field(FindAfterCardPlayedStateMachine(), "cardPlay");
			if (cardPlayField?.GetValue(__instance) is not CardPlay cardPlay)
			{
				return;
			}

			if (cardPlay.Card.Type == CardType.Attack
				&& TransformationTracker.IsActive("BookWorm", cardPlay.Card.Owner)
				&& cardPlay.Card.GetEnchantedReplayCount() == 0)
			{
				cardPlay.Card.BaseReplayCount = 1;
			}
		}
	}
}
