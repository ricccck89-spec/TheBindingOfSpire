using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Consumables;

namespace BindingOfTheSpire.Relics;

public class Terra : RelicModel
{
	private const decimal ShieldedTargetMultiplier = 1.5m;
	private const decimal BreakBlockGain = 5m;

	private bool _firstAttackAvailable;
	private decimal _firstAttackMultiplier = 1.0m;
	private CardPlay? _firstAttackCardPlay;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool ShowCounter => CombatManager.Instance.IsInProgress && _firstAttackAvailable;

	public override int DisplayAmount => (int)Math.Round(_firstAttackMultiplier * 100m);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new BlockVar(BreakBlockGain, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<GiantRock>(upgrade: true),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromKeyword(CardKeyword.Retain),
		HoverTipFactory.FromKeyword(CardKeyword.Exhaust)
	];

	public override Task BeforeCombatStart()
	{
		_firstAttackAvailable = false;
		_firstAttackMultiplier = 1.0m;
		_firstAttackCardPlay = null;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		_firstAttackMultiplier = RollDeterministicFirstAttackMultiplier();
		_firstAttackAvailable = true;
		_firstAttackCardPlay = null;
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();

		if (Owner.Creature.CombatState is { RoundNumber: 1 })
		{
			Flash();
			GiantRock giantRock = Owner.Creature.CombatState.CreateCard<GiantRock>(Owner);
			giantRock.UpgradeInternal();
			giantRock.FinalizeUpgradeInternal();
			giantRock.EnergyCost.SetThisCombat(0, reduceOnly: false);

			if (!giantRock.Keywords.Contains(CardKeyword.Retain))
			{
				giantRock.AddKeyword(CardKeyword.Retain);
			}

			if (!giantRock.Keywords.Contains(CardKeyword.Exhaust))
			{
				giantRock.AddKeyword(CardKeyword.Exhaust);
			}

			await CardPileCmd.AddGeneratedCardToCombat(giantRock, PileType.Hand, Owner);
		}
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (CombatManager.Instance.IsInProgress
			&& cardPlay.Card.Owner == Owner
			&& cardPlay.Card.Type == CardType.Attack
			&& cardPlay.IsFirstInSeries
			&& _firstAttackAvailable)
		{
			_firstAttackCardPlay = cardPlay;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_firstAttackCardPlay != null && cardPlay == _firstAttackCardPlay && cardPlay.IsLastInSeries)
		{
			_firstAttackAvailable = false;
			_firstAttackCardPlay = null;
			Status = RelicStatus.Normal;
			InvokeDisplayAmountChanged();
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
		if (dealer != Owner?.Creature || props.HasFlag(ValueProp.Unpowered))
		{
			return 1m;
		}

		decimal mult = 1m;

		if (target != null && target.Side != Owner.Creature.Side && target.Block > 0)
		{
			mult *= ShieldedTargetMultiplier;
		}

		if (cardSource?.Type == CardType.Attack)
		{
			bool isFirstAttack = _firstAttackAvailable
				|| (_firstAttackCardPlay != null && (cardPlay == null || cardPlay == _firstAttackCardPlay));

			if (isFirstAttack)
			{
				mult *= _firstAttackMultiplier;
			}
		}

		return mult;
	}

	public override async Task AfterBlockBroken(PlayerChoiceContext choiceContext, Creature target, Creature? breaker)
	{
		if (!CombatManager.Instance.IsInProgress
			|| breaker != Owner?.Creature
			|| target == null
			|| target.Side == Owner.Creature.Side)
		{
			return;
		}

		Flash();
		if (target.IsAlive)
		{
			await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1m, Owner.Creature, null);
		}

		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_firstAttackAvailable = false;
		_firstAttackMultiplier = 1.0m;
		_firstAttackCardPlay = null;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private decimal RollDeterministicFirstAttackMultiplier()
	{
		// Deterministic combat RNG + LuckService bias (no System.Random).
		float raw = Owner.RunState.Rng.Niche.NextFloat(0f, 1f);
		float luck = LuckService.GetLuck(Owner);

		double biased;
		if (luck > 0f)
		{
			double exp = 1.0 + Math.Min(luck, 20f) * 0.25;
			biased = 1.0 - Math.Pow(1.0 - raw, exp);
		}
		else if (luck < 0f)
		{
			double exp = 1.0 + Math.Min(-luck, 20f) * 0.25;
			biased = Math.Pow(raw, exp);
		}
		else
		{
			biased = raw;
		}

		decimal offset = Math.Round((decimal)Math.Clamp(biased, 0.0, 1.0), 2);
		return 1.00m + offset;
	}
}
