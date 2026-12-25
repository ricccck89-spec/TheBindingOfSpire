using System;
using System.Runtime.CompilerServices;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

internal static class SoulHeartDamageInterceptor
{
	private sealed class PropSlot
	{
		public ValueProp Flags;
	}

	private static readonly ConditionalWeakTable<Creature, PropSlot> StagedProps = new();
	private static readonly ValueProp FallbackFlags = ValueProp.Unblockable | ValueProp.Unpowered;
	private static readonly AccessTools.FieldRef<Creature, Action<int, int>?> HpChangedField =
		AccessTools.FieldRefAccess<Creature, Action<int, int>?>("CurrentHpChanged");
	private static readonly Action<Creature, int> SetCurrentHp =
		(Action<Creature, int>)Delegate.CreateDelegate(
			typeof(Action<Creature, int>),
			AccessTools.PropertySetter(typeof(Creature), "CurrentHp"));

	private static void Stage(Creature? target, ValueProp flags)
	{
		if (target is { IsPlayer: true })
		{
			StagedProps.GetOrCreateValue(target).Flags = flags;
		}
	}

	private static ValueProp Consume(Creature target)
	{
		if (!StagedProps.TryGetValue(target, out PropSlot? slot))
		{
			return FallbackFlags;
		}

		StagedProps.Remove(target);
		return slot.Flags;
	}

	private static void ApplyBossPenaltyIfNeeded(Creature victim)
	{
		if (victim.Player.RunState.CurrentRoom.RoomType != RoomType.Boss || IsaacPlugin.modSave.DevilRateReduced)
		{
			return;
		}

		var run = victim.Player.RunState;
		if (DevilAngelPoolHelper.AnyPlayerHasRelic<GoatHead>(run) || DevilAngelPoolHelper.AnyPlayerHasRelic<ActOfContrition>(run))
		{
			return;
		}

		IsaacPlugin.modSave.DevilRateReduced = true;
		IsaacPlugin.modSave.DevilRoomOpenRate /= 3f;
		IsaacPlugin.modSave.AngelRoomOpenRate /= 3f;
		IsaacPlugin.BroadcastRunStateIfHost();
		NTopBarDevilAngelPatch.Refresh();
	}

	[HarmonyPatch(typeof(Creature), "DamageBlockInternal")]
	private static class CaptureBlockDamageFlags
	{
		private static void Postfix(Creature __instance, ValueProp props) => Stage(__instance, props);
	}

	[HarmonyPatch(typeof(Hook), "ModifyUnblockedDamageTarget")]
	private static class CaptureUnblockedFlags
	{
		private static void Postfix(Creature __result, ValueProp props) => Stage(__result, props);
	}

	[HarmonyPatch(typeof(Hook), "ModifyPreBlockDamageTarget")]
	private static class CapturePreBlockFlags
	{
		private static void Postfix(Creature? __result, ValueProp props) => Stage(__result, props);
	}

	[HarmonyPatch(typeof(Creature), "LoseHpInternal")]
	private static class RouteHpLossThroughSoulHearts
	{
		private static bool Prefix(Creature __instance, ref HpLossResult __result, decimal amount, bool dryRun)
		{
			if (!__instance.IsPlayer)
			{
				return true;
			}

			ValueProp flags = Consume(__instance);
			if (amount <= 0m)
			{
				__result = default;
				return false;
			}

			int incoming = (int)amount;
			bool unblockable = flags.HasFlag(ValueProp.Unblockable);
			int redHp = __instance.CurrentHp;
			IsaacPlugin.modSave.SoulHeart.TryGetValue(__instance.Player.NetId, out int soulPool);

			bool absorbWithSoul = soulPool > 0 && (!unblockable || redHp <= 0);
			if (absorbWithSoul)
			{
				int absorbed = Math.Min(soulPool, incoming);
				int nextSoul = Math.Max(0, soulPool - incoming);
				if (!dryRun)
				{
					IsaacPlugin.modSave.SoulHeart[__instance.Player.NetId] = nextSoul;
					HpChangedField(__instance)?.Invoke(redHp, redHp);
				}

				__result = new HpLossResult
				{
					hpLost = absorbed,
					overkillAmount = Math.Max(0, incoming - soulPool),
					killed = redHp <= 0 && nextSoul <= 0
				};
				return false;
			}

			int redLost = Math.Min(redHp, incoming);
			int nextRed = Math.Max(0, redHp - incoming);
			if (!dryRun)
			{
				if (soulPool <= 0 && !unblockable)
				{
					ApplyBossPenaltyIfNeeded(__instance);
				}

				SetCurrentHp(__instance, nextRed);
			}

			__result = new HpLossResult
			{
				hpLost = redLost,
				overkillAmount = Math.Max(0, incoming - redHp),
				killed = nextRed <= 0 && soulPool <= 0
			};
			return false;
		}
	}

	[HarmonyPatch(typeof(Creature), "get_IsAlive")]
	private static class CheckAliveWithSoulHearts
	{
		private static bool Prefix(Creature __instance, ref bool __result)
		{
			if (!__instance.IsPlayer)
			{
				return true;
			}

			IsaacPlugin.modSave.SoulHeart.TryGetValue(__instance.Player.NetId, out int soulPool);
			__result = __instance.CurrentHp > 0 || soulPool > 0;
			return false;
		}
	}

	[HarmonyPatch(typeof(Creature), "CreateVisuals")]
	private static class AttachVisualOverrides
	{
		private static void Postfix(Creature __instance, NCreatureVisuals __result)
		{
			if (__instance.Monster is MonsterWrapperPet)
			{
				__result.Scale = new Vector2(-__result.Scale.X, __result.Scale.Y);
			}

			if (__instance.IsPlayer && __instance.Player != null)
			{
				CharacterCostumeOverlay.ScheduleApplyToVisuals(__instance.Player, __result);
			}
		}
	}
}
