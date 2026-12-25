using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class DeadEye : RelicModel
{
	private const int MaxStacks = 8;
	private const decimal BonusPerStack = 0.125m;
	private const int SwitchOrAoeDecay = 3;
	private const int IdleTurnDecay = 2;

	private bool _inCombat;
	private int _stacks;
	private Creature? _lockedTarget;
	private bool _singleTargetAttackPlayedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => _inCombat;

	public override int DisplayAmount => _stacks;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxStacks", MaxStacks),
		new IntVar("SwitchDecay", SwitchOrAoeDecay),
		new IntVar("TurnDecay", IdleTurnDecay)
	];

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_stacks = 0;
		_lockedTarget = null;
		_singleTargetAttackPlayedThisTurn = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_singleTargetAttackPlayedThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (dealer != Owner?.Creature
			|| props.HasFlag(ValueProp.Unpowered)
			|| cardSource?.Type != CardType.Attack
			|| cardSource.TargetType != TargetType.AnyEnemy
			|| _stacks <= 0)
		{
			return 1m;
		}

		int effectiveStacks = _stacks;
		if (target != null && _lockedTarget != null && _lockedTarget.IsAlive && target != _lockedTarget)
		{
			effectiveStacks = Math.Max(0, _stacks - SwitchOrAoeDecay);
		}

		return 1m + effectiveStacks * BonusPerStack;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}

		if (cardPlay.Card.TargetType == TargetType.AnyEnemy)
		{
			if (_lockedTarget != null && _lockedTarget.IsAlive && cardPlay.Target != null && cardPlay.Target != _lockedTarget)
			{
				_stacks = Math.Max(0, _stacks - SwitchOrAoeDecay);
				Flash();
			}

			if (cardPlay.Target != null)
			{
				_lockedTarget = cardPlay.Target;
			}

			UpdateCounterUi();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}

		if (cardPlay.Card.TargetType == TargetType.AnyEnemy)
		{
			_singleTargetAttackPlayedThisTurn = true;
			if (cardPlay.Target != null)
			{
				_lockedTarget = cardPlay.Target;
			}

			if (_stacks < MaxStacks)
			{
				_stacks++;
				Flash();
			}
		}
		else if (_stacks > 0)
		{
			_stacks = Math.Max(0, _stacks - SwitchOrAoeDecay);
			Flash();
		}

		UpdateCounterUi();
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side == CombatSide.Player && !_singleTargetAttackPlayedThisTurn && _stacks > 0)
		{
			_stacks = Math.Max(0, _stacks - IdleTurnDecay);
			UpdateCounterUi();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_inCombat = false;
		_stacks = 0;
		_lockedTarget = null;
		_singleTargetAttackPlayedThisTurn = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private void UpdateCounterUi()
	{
		Status = _stacks > 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}
}
