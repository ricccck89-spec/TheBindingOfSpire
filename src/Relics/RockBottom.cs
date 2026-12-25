using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class RockBottom : RelicModel
{
	private readonly Dictionary<ModelId, int> _peakBuffs = new Dictionary<ModelId, int>();

	private readonly Dictionary<ModelId, int> _combatRealBuffs = new Dictionary<ModelId, int>();

	private int _peakMaxHp;

	private int _realMaxHp;

	private bool _isInternalAdjust;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override int DisplayAmount => _peakBuffs.Count;

	public override bool ShowCounter => _peakBuffs.Count > 0;

	[SavedProperty]
	public string PeakBuffsData
	{
		get
		{
			if (_peakBuffs.Count == 0)
			{
				return string.Empty;
			}
			return string.Join(";", from kv in _peakBuffs
				orderby kv.Key.ToString(), StringComparer.Ordinal
				select $"{kv.Key}={kv.Value}");
		}
		set
		{
			AssertMutable();
			_peakBuffs.Clear();
			if (!string.IsNullOrWhiteSpace(value))
			{
				string[] entries = value.Split(';', StringSplitOptions.RemoveEmptyEntries);
				foreach (string entry in entries)
				{
					int eqIndex = entry.IndexOf('=');
					if (eqIndex <= 0)
					{
						continue;
					}
					string idText = entry.Substring(0, eqIndex);
					string amountText = entry.Substring(eqIndex + 1);
					if (!int.TryParse(amountText, out int amount) || amount <= 0)
					{
						continue;
					}
					try
					{
						ModelId id = ModelId.Deserialize(idText);
						_peakBuffs[id] = amount;
					}
					catch (Exception ex)
					{
						Log.Warn("[IsaacPlugin] RockBottom failed to parse saved buff entry '" + entry + "': " + ex.Message);
					}
				}
			}
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int PeakMaxHp
	{
		get
		{
			return _peakMaxHp;
		}
		set
		{
			AssertMutable();
			_peakMaxHp = Math.Max(0, value);
		}
	}

	[SavedProperty]
	public int RealMaxHp
	{
		get
		{
			return _realMaxHp;
		}
		set
		{
			AssertMutable();
			_realMaxHp = Math.Max(0, value);
		}
	}

	internal static bool IsEligibleBuff(PowerModel? power)
	{
		if (power == null || power.Type != PowerType.Buff)
		{
			return false;
		}
		if (power is ITemporaryPower || power.InstanceType != PowerInstanceType.None || !power.IsVisible)
		{
			return false;
		}
		if (power is BufferPower || power is IntangiblePower || power is ReversedChariotPower)
		{
			return false;
		}
		return true;
	}

	internal int GetPeak(ModelId id)
	{
		return _peakBuffs.TryGetValue(id, out int value) ? value : 0;
	}

	internal int GetCombatReal(ModelId id)
	{
		return _combatRealBuffs.TryGetValue(id, out int value) ? value : 0;
	}

	internal void SetCombatReal(ModelId id, int value)
	{
		if (value == 0)
		{
			_combatRealBuffs.Remove(id);
		}
		else
		{
			_combatRealBuffs[id] = value;
		}
	}

	internal void ClearCombatRealBuffs()
	{
		_combatRealBuffs.Clear();
	}

	internal bool RecordPeak(ModelId id, int amount)
	{
		if (amount <= 0)
		{
			return false;
		}
		if (_peakBuffs.TryGetValue(id, out int existing) && existing >= amount)
		{
			return false;
		}
		_peakBuffs[id] = amount;
		InvokeDisplayAmountChanged();
		return true;
	}

	internal void EnsureMaxHpInitialized(int currentMaxHp)
	{
		if (_peakMaxHp <= 0)
		{
			_peakMaxHp = currentMaxHp;
			_realMaxHp = currentMaxHp;
		}
		else if (_realMaxHp <= 0)
		{
			_realMaxHp = _peakMaxHp;
		}
	}

	public override Task AfterObtained()
	{
		Creature? creature = base.Owner?.Creature;
		if (creature != null)
		{
			_realMaxHp = creature.MaxHp;
			_peakMaxHp = Math.Max(_peakMaxHp, creature.MaxHp);
			if (creature.CombatState != null)
			{
				foreach (PowerModel power in creature.Powers)
				{
					if (IsEligibleBuff(power) && power.Amount > 0)
					{
						_combatRealBuffs[power.Id] = power.Amount;
						RecordPeak(power.Id, power.Amount);
					}
				}
			}
		}
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		Creature? creature = base.Owner?.Creature;
		if (creature == null)
		{
			return;
		}
		EnsureMaxHpInitialized(creature.MaxHp);
		if (_peakMaxHp > creature.MaxHp)
		{
			Flash();
			try
			{
				_isInternalAdjust = true;
				await CreatureCmd.SetMaxHp(creature, _peakMaxHp);
			}
			finally
			{
				_isInternalAdjust = false;
			}
		}
		if (_peakBuffs.Count == 0)
		{
			return;
		}
		bool flashed = false;
		foreach (KeyValuePair<ModelId, int> kv in _peakBuffs.OrderBy((KeyValuePair<ModelId, int> p) => p.Key.ToString(), StringComparer.Ordinal))
		{
			int peak = kv.Value;
			if (peak <= 0)
			{
				continue;
			}
			PowerModel? canonical = ModelDb.GetByIdOrNull<PowerModel>(kv.Key);
			if (!IsEligibleBuff(canonical))
			{
				continue;
			}
			int current = creature.GetPower(kv.Key)?.Amount ?? 0;
			if (peak > current)
			{
				if (!flashed)
				{
					Flash();
					flashed = true;
				}
				try
				{
					_isInternalAdjust = true;
					await PowerCmd.Apply(new ThrowingPlayerChoiceContext(), canonical!.ToMutable(), creature, peak - current, creature, null, silent: true);
				}
				finally
				{
					_isInternalAdjust = false;
				}
			}
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ClearCombatRealBuffs();
		return Task.CompletedTask;
	}

	public override Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount, Creature? applier, CardModel? cardSource)
	{
		if (!_isInternalAdjust && power.Owner == base.Owner?.Creature && IsEligibleBuff(power) && power.Amount > GetPeak(power.Id))
		{
			RecordPeak(power.Id, power.Amount);
		}
		return Task.CompletedTask;
	}

	private static class RockBottomPatches
	{
		private static readonly FieldInfo? PowerInternalDataField = AccessTools.Field(typeof(PowerModel), "_internalData");

		private static RockBottom? GetRockBottom(Creature? creature)
		{
			return creature?.Player?.Relics.OfType<RockBottom>().FirstOrDefault();
		}

		private static bool IsCombatActiveForLock(Creature? owner)
		{
			if (owner == null || !owner.IsAlive)
			{
				return false;
			}
			CombatManager? instance = CombatManager.Instance;
			return instance != null && instance.IsInProgress && !instance.IsEnding;
		}

		private static void ResetVigorTrackingIfNeeded(PowerModel power)
		{
			if (!(power is VigorPower) || PowerInternalDataField == null)
			{
				return;
			}
			object? data = PowerInternalDataField.GetValue(power);
			if (data == null)
			{
				return;
			}
			Type dataType = data.GetType();
			AccessTools.Field(dataType, "commandToModify")?.SetValue(data, null);
			AccessTools.Field(dataType, "amountWhenAttackStarted")?.SetValue(data, 0);
		}

		[HarmonyPatch(typeof(CombatManager), "StartCombatInternal")]
		private static class PatchStartCombatReset
		{
			private static void Prefix(CombatManager __instance)
			{
				CombatState? combatState = __instance.DebugOnlyGetState();
				if (combatState == null)
				{
					return;
				}
				foreach (var player in combatState.Players)
				{
					GetRockBottom(player.Creature)?.ClearCombatRealBuffs();
				}
			}
		}

		[HarmonyPatch(typeof(PowerCmd), "Apply", new Type[]
		{
			typeof(PlayerChoiceContext),
			typeof(PowerModel),
			typeof(Creature),
			typeof(decimal),
			typeof(Creature),
			typeof(CardModel),
			typeof(bool)
		})]
		private static class PatchPowerApply
		{
			private static bool Prefix(PowerModel power, Creature target, ref decimal amount, Creature? applier, ref Task __result)
			{
				if (!IsCombatActiveForLock(target) || amount == 0m || !IsEligibleBuff(power))
				{
					return true;
				}
				RockBottom? rockBottom = GetRockBottom(target);
				if (rockBottom == null || rockBottom._isInternalAdjust)
				{
					return true;
				}
				if (PowerCmd.FindExistingInstanceForStacking(power, target, applier) != null)
				{
					return true;
				}
				int delta = (int)amount;
				int prevReal = rockBottom.GetCombatReal(power.Id);
				int newReal = (power.AllowNegative ? (prevReal + delta) : Math.Max(0, prevReal + delta));
				rockBottom.SetCombatReal(power.Id, newReal);

				int peak = rockBottom.GetPeak(power.Id);
				if (newReal > peak)
				{
					peak = newReal;
					rockBottom.RecordPeak(power.Id, peak);
				}

				int effective = Math.Max(newReal, peak);
				if (effective <= 0)
				{
					rockBottom.Flash();
					__result = Task.CompletedTask;
					return false;
				}
				amount = effective;
				return true;
			}
		}

		[HarmonyPatch(typeof(PowerCmd), "ModifyAmount", new Type[]
		{
			typeof(PlayerChoiceContext),
			typeof(PowerModel),
			typeof(decimal),
			typeof(Creature),
			typeof(CardModel),
			typeof(bool)
		})]
		private static class PatchPowerModifyAmount
		{
			private static bool Prefix(PowerModel power, ref decimal offset, ref Task<int> __result)
			{
				if (power == null || !IsCombatActiveForLock(power.Owner) || offset == 0m || !IsEligibleBuff(power))
				{
					return true;
				}
				RockBottom? rockBottom = GetRockBottom(power.Owner);
				if (rockBottom == null || rockBottom._isInternalAdjust)
				{
					return true;
				}
				int delta = (int)offset;
				int prevReal = rockBottom.GetCombatReal(power.Id);
				int newReal = (power.AllowNegative ? (prevReal + delta) : Math.Max(0, prevReal + delta));
				rockBottom.SetCombatReal(power.Id, newReal);

				int peak = Math.Max(rockBottom.GetPeak(power.Id), Math.Max(0, power.Amount));
				if (newReal > peak)
				{
					peak = newReal;
				}
				rockBottom.RecordPeak(power.Id, peak);

				int effective = Math.Max(newReal, peak);
				int actualDelta = effective - power.Amount;
				if (actualDelta == 0)
				{
					if (delta < 0)
					{
						ResetVigorTrackingIfNeeded(power);
						rockBottom.Flash();
					}
					__result = Task.FromResult(power.Amount);
					return false;
				}
				offset = actualDelta;
				return true;
			}
		}

		[HarmonyPatch(typeof(PowerCmd), "Remove", new Type[] { typeof(PowerModel) })]
		private static class PatchPowerRemove
		{
			private static bool Prefix(PowerModel? power, ref Task __result)
			{
				if (power == null || !IsCombatActiveForLock(power.Owner) || !IsEligibleBuff(power))
				{
					return true;
				}
				RockBottom? rockBottom = GetRockBottom(power.Owner);
				if (rockBottom == null || rockBottom._isInternalAdjust)
				{
					return true;
				}
				rockBottom.SetCombatReal(power.Id, 0);
				int peak = Math.Max(rockBottom.GetPeak(power.Id), Math.Max(0, power.Amount));
				rockBottom.RecordPeak(power.Id, peak);
				if (peak > 0)
				{
					ResetVigorTrackingIfNeeded(power);
					rockBottom.Flash();
					__result = Task.CompletedTask;
					return false;
				}
				return true;
			}
		}

		[HarmonyPatch(typeof(CreatureCmd), "GainMaxHp")]
		private static class PatchGainMaxHp
		{
			private static bool Prefix(Creature creature, ref decimal amount, ref Task __result)
			{
				if (creature == null || amount <= 0m)
				{
					return true;
				}
				RockBottom? rockBottom = GetRockBottom(creature);
				if (rockBottom == null)
				{
					return true;
				}
				rockBottom.EnsureMaxHpInitialized(creature.MaxHp);
				rockBottom._realMaxHp += (int)amount;
				int target = Math.Max(rockBottom._realMaxHp, rockBottom._peakMaxHp);
				rockBottom._peakMaxHp = target;
				int visibleGain = Math.Max(0, target - creature.MaxHp);
				if (visibleGain == 0)
				{
					rockBottom.Flash();
					__result = Task.CompletedTask;
					return false;
				}
				amount = visibleGain;
				return true;
			}
		}

		[HarmonyPatch(typeof(CreatureCmd), "LoseMaxHp")]
		private static class PatchLoseMaxHp
		{
			private static bool Prefix(Creature creature, decimal amount, ref Task __result)
			{
				if (creature == null || amount <= 0m)
				{
					return true;
				}
				RockBottom? rockBottom = GetRockBottom(creature);
				if (rockBottom == null)
				{
					return true;
				}
				rockBottom.EnsureMaxHpInitialized(creature.MaxHp);
				rockBottom._realMaxHp = Math.Max(1, rockBottom._realMaxHp - (int)amount);
				rockBottom.Flash();
				__result = Task.CompletedTask;
				return false;
			}
		}

		[HarmonyPatch(typeof(CreatureCmd), "SetMaxHp")]
		private static class PatchSetMaxHp
		{
			private static void Prefix(Creature creature, ref decimal amount)
			{
				if (creature == null)
				{
					return;
				}
				RockBottom? rockBottom = GetRockBottom(creature);
				if (rockBottom == null || rockBottom._isInternalAdjust)
				{
					return;
				}
				rockBottom.EnsureMaxHpInitialized(creature.MaxHp);
				if (amount < rockBottom._peakMaxHp)
				{
					rockBottom._realMaxHp = Math.Max(0, (int)amount);
					amount = rockBottom._peakMaxHp;
					rockBottom.Flash();
				}
				else
				{
					int newMax = (int)amount;
					rockBottom._realMaxHp = Math.Max(rockBottom._realMaxHp, newMax);
					rockBottom._peakMaxHp = Math.Max(rockBottom._peakMaxHp, newMax);
				}
			}
		}
	}
}
