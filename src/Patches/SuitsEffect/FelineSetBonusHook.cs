using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches.SuitsEffect;

public class FelineSetBonusHook
{
	[HarmonyPatch(typeof(CreatureCmd), "Damage", new[]
	{
		typeof(PlayerChoiceContext),
		typeof(IEnumerable<DamageTargetData>),
		typeof(decimal),
		typeof(ValueProp),
		typeof(Creature),
		typeof(CardModel),
		typeof(CardPlay),
		typeof(ModifyDamageHookType)
	})]
	public static class PatchDamage
	{
		public static void Prefix(
			PlayerChoiceContext choiceContext,
			IEnumerable<DamageTargetData>? targetData,
			decimal amount,
			ValueProp props,
			Creature? dealer,
			CardModel? cardSource,
			CardPlay? cardPlay,
			ModifyDamageHookType modifyDamageHookType)
		{
			if (dealer is not { IsPlayer: true }
				|| cardSource == null
				|| props.HasFlag(ValueProp.Unpowered)
				|| targetData == null
				|| !TransformationTracker.IsActive("Guppy", dealer.Player))
			{
				return;
			}

			bool hasLivingEnemyTarget = targetData.Any(entry => entry.target is { IsPlayer: false, IsAlive: true });
			if (hasLivingEnemyTarget && dealer.Player.RunState.Rng.CombatCardGeneration.NextBool())
			{
				TaskHelper.RunSafely(SpawnFlyAsync(dealer));
			}
		}

		private static async Task SpawnFlyAsync(Creature dealer)
		{
			if (!dealer.IsAlive || !CombatManager.Instance.IsInProgress || dealer.Player == null)
			{
				return;
			}

			Creature? flyPet = await PlayerCmd.AddPet<Fly>(dealer.Player);
			if (flyPet?.Monster != null)
			{
				await flyPet.Monster.AfterAddedToRoom();
			}
		}
	}

	[HarmonyPatch(typeof(CombatManager), "StartCombatInternal")]
	public static class PatchFlight
	{
		public static void Prefix(CombatManager __instance)
		{
			CombatState? combatState = __instance.DebugOnlyGetState();
			if (combatState == null)
			{
				return;
			}

			foreach (Player player in combatState.Players)
			{
				if (TransformationTracker.IsActive("Guppy", player))
				{
					TaskHelper.RunSafely(
						PowerCmd.Apply<FlightPower>(new ThrowingPlayerChoiceContext(), player.Creature, 1m, player.Creature, null));
				}
			}
		}
	}
}
