using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class HolyGrail : RelicModel
{
	private const int BaseFlightStacks = 2;
	private const int MaxSoulHeartConversionPerCombat = 12;
	private const int MaxFlightRestorePerCombat = 2;

	private int _soulHeartsConvertedThisCombat;
	private int _pendingHealsForFlight;
	private int _flightRestoredThisCombat;
	private bool _handlingHeal;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 350;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(8m),
		new HealVar(8m),
		new PowerVar<FlightPower>(BaseFlightStacks),
		new BlockVar(4m, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<FlightPower>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		await CreatureCmd.Heal(Owner.Creature, DynamicVars.Heal.BaseValue);
	}

	public override async Task BeforeCombatStart()
	{
		ResetCombatState();
		Flash();
		await PowerCmd.Apply<FlightPower>(
			new ThrowingPlayerChoiceContext(),
			Owner.Creature,
			DynamicVars["FlightPower"].BaseValue,
			Owner.Creature,
			null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || !Owner.Creature.HasPower<FlightPower>())
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	private void ResetCombatState()
	{
		_soulHeartsConvertedThisCombat = 0;
		_pendingHealsForFlight = 0;
		_flightRestoredThisCombat = 0;
		_handlingHeal = false;
	}

	private async Task HandleCombatHealAsync(int overflow)
	{
		if (_handlingHeal || Owner?.Creature == null || Owner.Creature.IsDead || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		_handlingHeal = true;
		try
		{
			if (overflow > 0 && _soulHeartsConvertedThisCombat < MaxSoulHeartConversionPerCombat)
			{
				int grant = Math.Min(overflow, MaxSoulHeartConversionPerCombat - _soulHeartsConvertedThisCombat);
				if (grant > 0)
				{
					_soulHeartsConvertedThisCombat += grant;
					Flash();
					IsaacAttackVfx.PlayFamiliarAuraPulse(
						Owner.Creature,
						"HolyGrailOverflow",
						new Color(0.55f, 0.88f, 1.0f, 0.65f),
						maxScale: 2.3f,
						duration: 0.36f,
						AudioClipIds.RELIC_HOLY,
						0.45f);
					await SoulShieldCommand.GainSoulHeart(Owner, grant);
				}
			}

			_pendingHealsForFlight++;
			if (_pendingHealsForFlight >= 2
				&& _flightRestoredThisCombat < MaxFlightRestorePerCombat
				&& Owner.Creature.GetPowerAmount<FlightPower>() < BaseFlightStacks)
			{
				_pendingHealsForFlight -= 2;
				_flightRestoredThisCombat++;
				Flash();
				await PowerCmd.Apply<FlightPower>(
					new BlockingPlayerChoiceContext(),
					Owner.Creature,
					1m,
					Owner.Creature,
					null);
			}
		}
		finally
		{
			_handlingHeal = false;
		}
	}

	[HarmonyPatch(typeof(CreatureCmd), nameof(CreatureCmd.Heal))]
	private static class HolyGrailHealHook
	{
		private readonly record struct HealState(HolyGrail Relic, int Overflow);

		private static void Prefix(Creature? creature, ref decimal amount, out HealState? __state)
		{
			__state = null;
			if (!CombatManager.Instance.IsInProgress
				|| creature is not { IsPlayer: true, Player: { } player }
				|| creature.IsDead
				|| amount <= 0m)
			{
				return;
			}

			// Lookup per-player relic instance by matching Owner.NetId to prevent multiplayer crosstalk.
			HolyGrail? grail = player.Relics
				.OfType<HolyGrail>()
				.FirstOrDefault(r => r.Owner != null && r.Owner.NetId == player.NetId);

			if (grail == null || grail._handlingHeal)
			{
				return;
			}

			if (creature.HasPower<FlightPower>())
			{
				amount = Math.Ceiling(amount * 1.5m);
			}

			int missingHp = Math.Max(0, creature.MaxHp - creature.CurrentHp);
			int effectiveHeal = (int)Math.Floor(amount);
			int overflow = Math.Max(0, effectiveHeal - missingHp);
			__state = new HealState(grail, overflow);
		}

		private static void Postfix(ref Task __result, HealState? __state)
		{
			if (__state is { } state && __result != null)
			{
				__result = ContinueAfterHealAsync(__result, state);
			}
		}

		private static async Task ContinueAfterHealAsync(Task original, HealState state)
		{
			await original;
			await state.Relic.HandleCombatHealAsync(state.Overflow);
		}
	}
}
