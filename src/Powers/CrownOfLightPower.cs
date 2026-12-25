using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

public class CrownOfLightPower : PowerModel
{
	private static readonly MethodInfo? DamagePropsSetter =
		AccessTools.PropertySetter(typeof(AttackCommand), nameof(AttackCommand.DamageProps));

	private CardPlay? _activeCardPlay;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DynamicVar("DamageMult", 1.75m)
	];

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == Owner?.Player
			&& cardPlay.Card.Type == CardType.Attack
			&& cardPlay.IsFirstInSeries
			&& Amount > 0)
		{
			_activeCardPlay = cardPlay;
		}

		return Task.CompletedTask;
	}

	public override Task BeforeAttack(AttackCommand command)
	{
		if (command.Attacker != Owner
			|| _activeCardPlay == null
			|| (command.CardPlay != null && command.CardPlay != _activeCardPlay)
			|| command.ModelSource is not CardModel card
			|| card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}

		if (!command.DamageProps.HasFlag(ValueProp.Unblockable))
		{
			DamagePropsSetter?.Invoke(command, [command.DamageProps | ValueProp.Unblockable]);
		}

		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner,
			"CrownOfLight",
			new Color(0.55f, 0.92f, 1.0f, 0.65f),
			maxScale: 2.2f,
			duration: 0.30f,
			AudioClipIds.RELIC_HOLY,
			0.42f);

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

		bool activeForThisCard = (_activeCardPlay != null && (cardPlay == null || cardPlay == _activeCardPlay))
			|| (_activeCardPlay == null && Amount > 0);

		return activeForThisCard ? 1.75m : 1m;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_activeCardPlay == null || cardPlay != _activeCardPlay || !cardPlay.IsLastInSeries)
		{
			return;
		}

		_activeCardPlay = null;
		Flash();
		await PowerCmd.Decrement(this);
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != Owner?.Side)
		{
			return;
		}

		_activeCardPlay = null;
		await PowerCmd.Remove(this);
	}
}
