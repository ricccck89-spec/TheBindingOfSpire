using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Neptunus : RelicModel
{
	private const int MaxWaterPressure = 6;
	private const int ReleaseThreshold = 2;
	private const decimal BonusPercentPerStack = 0.2m;
	private const int BaseBoltDamage = 3;

	private int _waterPressure;
	private bool _playedAttackThisTurn;
	private int _burstPressure;
	private CardPlay? _burstCardPlay;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool ShowCounter => CombatManager.Instance.IsInProgress;

	public override int DisplayAmount => _waterPressure;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(BaseBoltDamage, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	private void SetPressure(int value)
	{
		_waterPressure = Math.Clamp(value, 0, MaxWaterPressure);
		Status = _waterPressure >= ReleaseThreshold ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}

	public override Task BeforeCombatStart()
	{
		_playedAttackThisTurn = false;
		_burstPressure = 0;
		_burstCardPlay = null;
		SetPressure(0);
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return Task.CompletedTask;
		}

		_playedAttackThisTurn = false;
		Status = _waterPressure >= ReleaseThreshold ? RelicStatus.Active : RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Owner != Owner
			|| !cardPlay.IsFirstInSeries
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}

		_playedAttackThisTurn = true;
		if (_waterPressure >= ReleaseThreshold)
		{
			_burstPressure = _waterPressure;
			_burstCardPlay = cardPlay;
			SetPressure(0);
			Flash();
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
		if (dealer != Owner?.Creature || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 1m;
		}

		if (_burstCardPlay != null && (cardPlay == null || cardPlay == _burstCardPlay))
		{
			return 1m + _burstPressure * BonusPercentPerStack;
		}

		if (_burstCardPlay == null && _waterPressure >= ReleaseThreshold)
		{
			return 1m + _waterPressure * BonusPercentPerStack;
		}

		return 1m;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || cardPlay.Card.Owner != Owner)
		{
			return;
		}

		if (_burstCardPlay != null && cardPlay == _burstCardPlay && cardPlay.IsLastInSeries)
		{
			int bolts = _burstPressure;
			_burstPressure = 0;
			_burstCardPlay = null;

			await FireWaterBoltsAsync(choiceContext, bolts);
			return;
		}

		if (cardPlay.Card.Type != CardType.Attack && cardPlay.IsFirstInSeries && _waterPressure < MaxWaterPressure)
		{
			SetPressure(_waterPressure + 1);
		}
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (Owner?.Creature == null || side != Owner.Creature.Side)
		{
			return Task.CompletedTask;
		}

		if (!_playedAttackThisTurn && _waterPressure < MaxWaterPressure)
		{
			Flash();
			SetPressure(_waterPressure + 2);
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom _)
	{
		_playedAttackThisTurn = false;
		_burstPressure = 0;
		_burstCardPlay = null;
		SetPressure(0);
		return Task.CompletedTask;
	}

	private async Task FireWaterBoltsAsync(PlayerChoiceContext choiceContext, int boltCount)
	{
		if (boltCount <= 0 || Owner?.Creature?.CombatState == null)
		{
			return;
		}

		int strength = Owner.Creature.GetPowerAmount<StrengthPower>();
		decimal boltDamage = Math.Max(0, BaseBoltDamage + strength);

		for (int i = 0; i < boltCount; i++)
		{
			List<Creature> aliveEnemies = Owner.Creature.CombatState.HittableEnemies
				.Where(e => e.IsAlive)
				.ToList();

			if (aliveEnemies.Count == 0)
			{
				break;
			}

			Creature target = Owner.RunState.Rng.CombatTargets.NextItem(aliveEnemies);
			IsaacAttackVfx.PlayFamiliarTearShot(
				Owner.Creature,
				target,
				"Neptunus",
				new Color(0.18f, 0.72f, 1.0f),
				scale: 1.9f,
				playSfx: i == 0);

			if (boltDamage > 0m)
			{
				await CreatureCmd.Damage(
					choiceContext,
					target,
					boltDamage,
					ValueProp.Unpowered,
					Owner.Creature);
			}
		}
	}
}
