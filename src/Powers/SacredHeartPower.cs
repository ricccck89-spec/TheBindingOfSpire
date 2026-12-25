using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

public class SacredHeartPower : PowerModel
{
	private const decimal BaseAttackMultiplier = 1.8m;
	private const decimal FirstAttackMultiplier = 2.5m;
	private const decimal RandomTargetBonusDamage = 4m;
	private const int MaxOverflowBlock = 15;

	private bool _firstAttackAvailable = true;
	private CardPlay? _firstAttackCardPlay;
	private readonly HashSet<Creature> _vulnAppliedThisFirstAttack = new();
	private bool _isResolvingHoming;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner?.Side)
		{
			_firstAttackAvailable = true;
			_firstAttackCardPlay = null;
			_vulnAppliedThisFirstAttack.Clear();
		}

		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner?.Player
			&& cardPlay.Card.Type == CardType.Attack
			&& cardPlay.IsFirstInSeries
			&& _firstAttackAvailable)
		{
			_firstAttackAvailable = false;
			_firstAttackCardPlay = cardPlay;
			_vulnAppliedThisFirstAttack.Clear();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_firstAttackCardPlay != null && cardPlay == _firstAttackCardPlay && cardPlay.IsLastInSeries)
		{
			_firstAttackCardPlay = null;
			_vulnAppliedThisFirstAttack.Clear();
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
		if (dealer != Owner || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 1m;
		}

		bool isFirst = _firstAttackAvailable
			|| (_firstAttackCardPlay != null && (cardPlay == null || cardPlay == _firstAttackCardPlay));

		decimal mult = isFirst ? FirstAttackMultiplier : BaseAttackMultiplier;

		if (Owner.GetPower<WeakPower>() is { } weakPower)
		{
			decimal weakFactor = weakPower.ModifyDamageMultiplicative(target, amount, props, dealer, cardSource, cardPlay);
			if (weakFactor > 0m && weakFactor < 1m)
			{
				mult /= weakFactor;
			}
		}

		return mult;
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (_isResolvingHoming
			|| dealer != Owner
			|| target == null
			|| target.Side == Owner.Side
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		if (_firstAttackCardPlay != null
			&& cardSource != null
			&& cardSource == _firstAttackCardPlay.Card
			&& target.IsAlive
			&& _vulnAppliedThisFirstAttack.Add(target))
		{
			await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1m, Owner, cardSource);
		}

		if (cardSource is { Type: CardType.Attack, TargetType: TargetType.RandomEnemy })
		{
			Creature? homingTarget = target.IsAlive
				? target
				: CombatState?.HittableEnemies.Where(e => e.IsAlive).OrderBy(e => e.CurrentHp).FirstOrDefault();

			if (homingTarget != null)
			{
				_isResolvingHoming = true;
				try
				{
					Flash();
					IsaacAttackVfx.PlayTearSplitBurst(homingTarget, new Color(0.76f, 0.28f, 1.0f));
					await CreatureCmd.Damage(
						choiceContext,
						homingTarget,
						RandomTargetBonusDamage,
						ValueProp.Unblockable | ValueProp.Unpowered,
						Owner);
				}
				finally
				{
					_isResolvingHoming = false;
				}
			}
		}

		int overflow = 0;
		if (result.WasTargetKilled && result.OverkillDamage > 0)
		{
			overflow = result.OverkillDamage;
		}
		else if (result.WasBlockBroken && !result.WasTargetKilled && result.UnblockedDamage > 0)
		{
			overflow = result.UnblockedDamage;
		}

		if (overflow <= 0 || CombatState == null)
		{
			return;
		}

		Creature? nextTarget = CombatState.HittableEnemies
			.Where(e => e != target && e.IsAlive)
			.OrderBy(e => e.CurrentHp)
			.FirstOrDefault();

		_isResolvingHoming = true;
		try
		{
			if (nextTarget != null)
			{
				Flash();
				IsaacAttackVfx.PlayFamiliarTearShot(
					Owner,
					nextTarget,
					"SacredHeart",
					new Color(0.78f, 0.26f, 1.0f),
					scale: 2.2f,
					playSfx: true);
				await CreatureCmd.Damage(
					choiceContext,
					nextTarget,
					overflow,
					ValueProp.Unblockable | ValueProp.Unpowered,
					Owner);
			}
			else if (CombatState.HittableEnemies.Any(e => e.IsAlive))
			{
				int blockGain = Math.Min(overflow, MaxOverflowBlock);
				if (blockGain > 0)
				{
					Flash();
					await CreatureCmd.GainBlock(Owner, blockGain, ValueProp.Unpowered, null);
				}
			}
		}
		finally
		{
			_isResolvingHoming = false;
		}
	}
}
