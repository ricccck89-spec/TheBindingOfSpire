using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Damocles (达摩克利斯之剑) — faithful to Repentance wiki rules:
/// - Doubles combat end relic rewards while active.
/// - Does NOT start ticking until the player takes unblocked non-self damage from an enemy.
/// - Once armed, rolls 1/10000 every 4 game frames (~0.1333s at 30fps; avg ~22.25 min, median ~15m24s).
///   Constant independent probability — further hits do NOT increase the chance.
/// - In singleplayer, rolls using real elapsed combat time.
/// - In multiplayer, rolls deterministically per player turn (337 ticks ≈ 45s/turn) using synced Niche RNG
///   to guarantee zero StateDivergence across clients.
/// </summary>
public class Damocles : RelicModel
{
	private const int UsedUpSentinel = -1;
	private const int DropDenominator = 10000;
	private const double TickIntervalMs = 4000.0 / 30.0; // 4 ticks at 30 fps ≈ 133.33 ms
	private const int MultiplayerTicksPerTurn = 337;      // ≈ 45s of 4-frame ticks per turn

	private int _currentChance = 0; // Kept for save compatibility: <0 used up, 0 dormant, >0 armed (elapsed seconds)
	private bool _dieNextTime;
	private int _elapsedTicks;
	private ulong _lastTickMsec;
	private bool _isFalling;

	public override bool IsUsedUp => _currentChance < 0 || Status == RelicStatus.Disabled;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 350;

	public override int DisplayAmount => IsUsedUp ? 0 : ElapsedSeconds;

	public override bool ShowCounter => !IsUsedUp && IsTriggered;

	public bool IsTriggered => !IsUsedUp && (_elapsedTicks > 0 || _currentChance > 0 || _dieNextTime);

	private int ElapsedSeconds => (int)Math.Floor(_elapsedTicks * (TickIntervalMs / 1000.0));

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Chance", 0)
	];

	[SavedProperty]
	public int CurrentChance
	{
		get => _currentChance;
		set
		{
			AssertMutable();
			Log.Info($"Saved chance: {value}");
			if (value < 0)
			{
				_currentChance = UsedUpSentinel;
				_dieNextTime = false;
				_elapsedTicks = 0;
				Status = RelicStatus.Disabled;
				InvokeDisplayAmountChanged();
				return;
			}

			_currentChance = value;
			if (_currentChance > 0)
			{
				Status = RelicStatus.Active;
			}
			DynamicVars["Chance"].BaseValue = ElapsedSeconds;
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int ElapsedTicks
	{
		get => _elapsedTicks;
		set
		{
			AssertMutable();
			_elapsedTicks = Math.Max(0, value);
			if (!IsUsedUp && _elapsedTicks > 0 && _currentChance == 0)
			{
				_currentChance = 1;
				Status = RelicStatus.Active;
			}
			DynamicVars["Chance"].BaseValue = ElapsedSeconds;
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public bool DieNextTime
	{
		get => _dieNextTime;
		set
		{
			AssertMutable();
			if (_currentChance < 0)
			{
				_dieNextTime = false;
				Status = RelicStatus.Disabled;
				return;
			}

			_dieNextTime = value;
			if (_dieNextTime)
			{
				Status = RelicStatus.Active;
			}
		}
	}

	private static bool IsMultiplayerRun()
	{
		NetGameType? netType = RunManager.Instance?.NetService?.Type;
		return netType == NetGameType.Host || netType == NetGameType.Client;
	}

	public override Task AfterObtained()
	{
		CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		_lastTickMsec = IsTriggered ? Time.GetTicksMsec() : 0UL;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		if (!IsUsedUp)
		{
			room.AddExtraReward(Owner, new RelicReward(Owner));
		}
		_lastTickMsec = 0UL;
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (IsUsedUp || _isFalling || !IsTriggered || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}
		if (side != Owner.Creature.Side)
		{
			return;
		}

		int ticksToRoll;
		if (IsMultiplayerRun())
		{
			ticksToRoll = MultiplayerTicksPerTurn;
		}
		else
		{
			ulong now = Time.GetTicksMsec();
			if (_lastTickMsec == 0UL || now <= _lastTickMsec)
			{
				_lastTickMsec = now;
				return;
			}
			double elapsedMs = now - _lastTickMsec;
			ticksToRoll = (int)Math.Floor(elapsedMs / TickIntervalMs);
			if (ticksToRoll <= 0)
			{
				return;
			}
			// Cap single catch-up burst to 30 minutes to avoid runaway loops after pausing/alt-tab
			ticksToRoll = Math.Min(ticksToRoll, 13500);
			_lastTickMsec += (ulong)Math.Round(ticksToRoll * TickIntervalMs);
		}

		await RollSwordTicksAsync(ticksToRoll);
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (IsUsedUp
			|| !CombatManager.Instance.IsInProgress
			|| target != Owner.Creature
			|| result.UnblockedDamage <= 0
			|| dealer is not { IsEnemy: true }
			|| result.Props.HasFlag(ValueProp.Unpowered))
		{
			return Task.CompletedTask;
		}

		// Repentance wiki: only the first non-self enemy hit arms the timer; subsequent hits do NOT raise the odds.
		if (!IsTriggered)
		{
			Flash();
			_elapsedTicks = 1;
			_currentChance = 1;
			_lastTickMsec = Time.GetTicksMsec();
			Status = RelicStatus.Active;
			DynamicVars["Chance"].BaseValue = ElapsedSeconds;
			InvokeDisplayAmountChanged();
			CharacterCostumeOverlay.RefreshPlayerVisuals(Owner, immediateDamoclesSpin: true);
		}

		return Task.CompletedTask;
	}

	private async Task RollSwordTicksAsync(int ticks)
	{
		if (ticks <= 0 || Owner?.Creature == null || !Owner.Creature.IsAlive || IsUsedUp || _isFalling)
		{
			return;
		}

		bool triggered = false;
		for (int i = 0; i < ticks; i++)
		{
			_elapsedTicks++;
			if (Owner.RunState.Rng.Niche.NextInt(0, DropDenominator) == 0)
			{
				triggered = true;
				break;
			}
		}

		_currentChance = Math.Max(1, ElapsedSeconds);
		DynamicVars["Chance"].BaseValue = ElapsedSeconds;
		InvokeDisplayAmountChanged();

		if (triggered)
		{
			await TriggerSwordFallAsync();
		}
	}

	private async Task TriggerSwordFallAsync()
	{
		if (_isFalling || IsUsedUp)
		{
			return;
		}
		_isFalling = true;
		Flash();
		DieNextTime = false;
		CurrentChance = UsedUpSentinel;
		Status = RelicStatus.Disabled;

		try
		{
			await CharacterCostumeOverlay.PlayDamoclesFallAsync(Owner);
			CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Damocles fall VFX failed: {ex.Message}");
		}

		await CreatureCmd.Kill(Owner.Creature);
	}
}
