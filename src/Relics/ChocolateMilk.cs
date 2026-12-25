using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class ChocolateMilk : RelicModel
{
	private const int MaxCharge = 6;
	private const decimal BonusPerCharge = 0.25m;
	private const decimal UnchargedRepeatMultiplier = 0.85m;
	private const decimal FullChargeSplashRatio = 0.35m;

	private int _charge;
	private bool _inCombat;
	private int _attacksPlayedThisTurn;
	private bool _quickTapDrewThisTurn;
	private CardModel? _activeAttackCard;
	private int _activeAttackCharge;
	private int _activeAttackOrdinal;
	private bool _isSplashing;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override bool ShowCounter => _inCombat;

	public override int DisplayAmount => _charge;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxCharge", MaxCharge),
		new IntVar("PercentPerCharge", 25m),
		new IntVar("SplashPercent", 35m),
		new IntVar("PenaltyPercent", 15m)
	];

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_charge = 0;
		_attacksPlayedThisTurn = 0;
		_quickTapDrewThisTurn = false;
		_activeAttackCard = null;
		_activeAttackCharge = 0;
		_activeAttackOrdinal = 0;
		_isSplashing = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_attacksPlayedThisTurn = 0;
			_quickTapDrewThisTurn = false;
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
			|| cardSource?.Type != CardType.Attack)
		{
			return 1m;
		}

		// While executing the currently played Attack card, use its locked charge & ordinal.
		if (_activeAttackCard != null && cardSource == _activeAttackCard)
		{
			if (_activeAttackCharge > 0)
			{
				return 1m + _activeAttackCharge * BonusPerCharge;
			}

			return _activeAttackOrdinal >= 2 ? UnchargedRepeatMultiplier : 1m;
		}

		// Live hand preview before playing.
		if (_charge > 0)
		{
			return 1m + _charge * BonusPerCharge;
		}

		return _attacksPlayedThisTurn >= 1 ? UnchargedRepeatMultiplier : 1m;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner || !CombatManager.Instance.IsInProgress)
		{
			return Task.CompletedTask;
		}

		if (cardPlay.Card.Type == CardType.Attack)
		{
			_attacksPlayedThisTurn++;
			_activeAttackCard = cardPlay.Card;
			_activeAttackCharge = _charge;
			_activeAttackOrdinal = _attacksPlayedThisTurn;
			if (_charge > 0)
			{
				_charge = 0;
				Status = RelicStatus.Normal;
				InvokeDisplayAmountChanged();
				Flash();
			}
		}

		return Task.CompletedTask;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_isSplashing
			|| !CombatManager.Instance.IsInProgress
			|| command?.Attacker != Owner?.Creature
			|| command.Results == null
			|| _activeAttackCard == null
			|| command.ModelSource != _activeAttackCard
			|| _activeAttackCharge < MaxCharge)
		{
			return;
		}

		ICombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		HashSet<Creature> hitTargets = [];
		int totalDamage = 0;
		foreach (IEnumerable<DamageResult> wave in command.Results)
		{
			if (wave == null)
			{
				continue;
			}

			foreach (DamageResult result in wave)
			{
				if (result.Receiver != null && result.Receiver.IsEnemy && result.TotalDamage > 0)
				{
					hitTargets.Add(result.Receiver);
					totalDamage += result.TotalDamage;
				}
			}
		}

		if (totalDamage <= 0 || hitTargets.Count == 0)
		{
			return;
		}

		List<Creature> otherEnemies = combatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && !hitTargets.Contains(enemy))
			.ToList();
		if (otherEnemies.Count == 0)
		{
			return;
		}

		int splashDamage = Math.Max(1, (int)Math.Floor(totalDamage * FullChargeSplashRatio));
		_isSplashing = true;
		try
		{
			Flash();
			foreach (Creature other in otherEnemies)
			{
				IsaacAttackVfx.PlayTearSplitBurst(other, new Godot.Color(0.55f, 0.32f, 0.16f, 0.95f));
			}

			await CreatureCmd.Damage(
				choiceContext,
				otherEnemies,
				splashDamage,
				ValueProp.Unpowered,
				Owner.Creature);
		}
		finally
		{
			_isSplashing = false;
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		if (cardPlay.Card.Type == CardType.Attack)
		{
			bool shouldQuickTapDraw = _activeAttackCard == cardPlay.Card
				&& _activeAttackCharge == 0
				&& !_quickTapDrewThisTurn;

			_activeAttackCard = null;
			_activeAttackCharge = 0;
			_activeAttackOrdinal = 0;

			if (shouldQuickTapDraw && Owner.Creature.IsAlive)
			{
				_quickTapDrewThisTurn = true;
				Flash();
				await CardPileCmd.Draw(context, 1m, Owner);
			}
		}
		else
		{
			AddCharge(1);
		}
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side == CombatSide.Player && Owner?.PlayerCombatState != null)
		{
			int leftoverEnergy = Owner.PlayerCombatState.Energy;
			if (leftoverEnergy > 0)
			{
				AddCharge(leftoverEnergy);
			}
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_inCombat = false;
		_charge = 0;
		_attacksPlayedThisTurn = 0;
		_quickTapDrewThisTurn = false;
		_activeAttackCard = null;
		_activeAttackCharge = 0;
		_activeAttackOrdinal = 0;
		_isSplashing = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private void AddCharge(int delta)
	{
		if (delta <= 0 || _charge >= MaxCharge)
		{
			return;
		}

		_charge = Math.Min(MaxCharge, _charge + delta);
		Status = _charge > 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}
}
