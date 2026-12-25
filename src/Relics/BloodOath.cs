using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BloodOath : RelicModel, IClickableRelic
{
	private const int MaxOathCount = 45;
	private const int ManualOathDrain = 15;
	private const int MaxInitialSoulShield = 12;

	private int _counter;
	private bool _triggeredThisAct;
	private bool _bloodBladeTriggeredThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 200;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _counter;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public bool Activated
	{
		get
		{
			if (CombatManager.Instance.IsInProgress || Owner?.Creature == null)
			{
				return false;
			}

			int drain = GetManualDrainAmount();
			return drain > 0 && Owner.Creature.CurrentHp > drain;
		}
	}

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			Log.Info($"Saved counter: {value}");
			_counter = Math.Clamp(value, 0, MaxOathCount);
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public bool TriggeredThisAct
	{
		get => _triggeredThisAct;
		set
		{
			AssertMutable();
			Log.Info($"TriggeredThisAct: {value}");
			_triggeredThisAct = value;
		}
	}

	private int GetManualDrainAmount() =>
		Math.Min(ManualOathDrain, Math.Max(0, MaxOathCount - _counter));

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || CombatManager.Instance.IsInProgress || Owner?.Creature == null)
		{
			return;
		}

		int drain = GetManualDrainAmount();
		if (drain <= 0 || Owner.Creature.CurrentHp <= drain)
		{
			return;
		}

		Flash([Owner.Creature]);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_IV_BAG, 0.72f);
		VfxCmd.PlayOnCreatureCenter(Owner.Creature, "vfx/vfx_bloody_impact");

		await CreatureCmd.Damage(
			playerChoiceContext,
			Owner.Creature,
			drain,
			ValueProp.Unblockable | ValueProp.Unpowered,
			Owner.Creature);

		_counter = Math.Min(MaxOathCount, _counter + drain);
		InvokeDisplayAmountChanged();
	}

	public override Task AfterActEntered()
	{
		_triggeredThisAct = false;
		_counter = 0;
		_bloodBladeTriggeredThisTurn = false;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		_bloodBladeTriggeredThisTurn = false;

		if (!TriggeredThisAct)
		{
			TriggeredThisAct = true;
			int keepHp = Math.Max(1, (int)Math.Ceiling(Owner.Creature.MaxHp * 0.15m));
			int excessHp = Math.Max(0, Owner.Creature.CurrentHp - keepHp);
			int remainingCap = Math.Max(0, MaxOathCount - _counter);
			int drain = Math.Min(remainingCap, excessHp);

			if (drain > 0)
			{
				Flash([Owner.Creature]);
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_IV_BAG, 0.68f);
				VfxCmd.PlayOnCreatureCenter(Owner.Creature, "vfx/vfx_bloody_impact");

				await CreatureCmd.Damage(
					new ThrowingPlayerChoiceContext(),
					Owner.Creature,
					drain,
					ValueProp.Unblockable | ValueProp.Unpowered,
					Owner.Creature);

				int soulShield = Math.Min(MaxInitialSoulShield, drain / 3);
				if (soulShield > 0)
				{
					await SoulShieldCommand.GainSoulHeart(Owner, soulShield);
				}

				_counter = Math.Min(MaxOathCount, _counter + drain);
				InvokeDisplayAmountChanged();
			}
		}

		int strength = _counter / 10;
		if (strength > 0)
		{
			Flash([Owner.Creature]);
			await PowerCmd.Apply<StrengthPower>(
				new ThrowingPlayerChoiceContext(),
				Owner.Creature,
				strength,
				Owner.Creature,
				null);
		}
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner.Creature.Side)
		{
			_bloodBladeTriggeredThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_bloodBladeTriggeredThisTurn
			|| _counter < 2
			|| cardPlay?.Card?.Owner != Owner
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		ICombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		List<Creature> aliveEnemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		int bleedDamage = _counter / 2;
		if (bleedDamage <= 0)
		{
			return;
		}

		_bloodBladeTriggeredThisTurn = true;
		List<Creature> targets = [];
		if (cardPlay.Target is { IsEnemy: true, IsAlive: true })
		{
			targets.Add(cardPlay.Target);
			List<Creature> others = aliveEnemies.Where(e => e != cardPlay.Target).ToList();
			if (others.Count > 0)
			{
				targets.Add(Owner.RunState.Rng.CombatTargets.NextItem(others));
			}
		}
		else
		{
			List<Creature> pool = [.. aliveEnemies];
			Creature first = Owner.RunState.Rng.CombatTargets.NextItem(pool);
			targets.Add(first);
			pool.Remove(first);
			if (pool.Count > 0)
			{
				targets.Add(Owner.RunState.Rng.CombatTargets.NextItem(pool));
			}
		}

		Flash();
		foreach (Creature target in targets)
		{
			VfxCmd.PlayOnCreatureCenter(target, "vfx/vfx_bloody_impact");
		}

		await CreatureCmd.Damage(
			choiceContext,
			targets,
			bleedDamage,
			ValueProp.Unblockable | ValueProp.Unpowered,
			Owner.Creature);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_bloodBladeTriggeredThisTurn = false;
		return Task.CompletedTask;
	}
}
