using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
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

public class MutantSpider : RelicModel
{
	private const int ReloadCardsRequired = 2;
	private const decimal ReloadDamageMultiplier = 0.85m;

	private bool _inCombat;
	private bool _isVolleyReady = true;
	private int _nonAttacksSinceVolley;
	private CardModel? _consumingVolleyCard;

	public bool IsVolleyReady => !_inCombat || _isVolleyReady;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => _inCombat && !_isVolleyReady;

	public override int DisplayAmount => _nonAttacksSinceVolley;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Times", 4m),
		new IntVar("DamagePercent", 45m),
		new IntVar("ReloadPenalty", 15m),
		new IntVar("ReloadCards", ReloadCardsRequired)
	];

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_isVolleyReady = true;
		_nonAttacksSinceVolley = 0;
		_consumingVolleyCard = null;
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_isVolleyReady = true;
			_nonAttacksSinceVolley = 0;
			_consumingVolleyCard = null;
			Status = RelicStatus.Active;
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
		if (dealer != Owner?.Creature
			|| props.HasFlag(ValueProp.Unpowered)
			|| cardSource?.Type != CardType.Attack)
		{
			return 1m;
		}

		if (IsVolleyReady)
		{
			return MultiShotHelper.GetMultiShotDamageMultiplier(this, amount, props, dealer, cardSource);
		}

		// Reloading state: single-shot attack takes -15% damage penalty.
		if (amount > 0m && amount * ReloadDamageMultiplier < 1m)
		{
			return 1m / amount;
		}

		return ReloadDamageMultiplier;
	}

	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		return MultiShotHelper.ApplyMultiShotHitCount(this, attack, hitCount);
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner || !CombatManager.Instance.IsInProgress)
		{
			return Task.CompletedTask;
		}

		if (cardPlay.Card.Type == CardType.Attack && _isVolleyReady && cardPlay.IsFirstInSeries)
		{
			_consumingVolleyCard = cardPlay.Card;
			Flash();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner || !CombatManager.Instance.IsInProgress)
		{
			return Task.CompletedTask;
		}

		if (cardPlay.Card.Type == CardType.Attack)
		{
			if (_consumingVolleyCard != null && cardPlay.Card == _consumingVolleyCard)
			{
				_consumingVolleyCard = null;
				_isVolleyReady = false;
				_nonAttacksSinceVolley = 0;
				Status = RelicStatus.Normal;
				InvokeDisplayAmountChanged();
			}
		}
		else if (!_isVolleyReady)
		{
			_nonAttacksSinceVolley++;
			if (_nonAttacksSinceVolley >= ReloadCardsRequired)
			{
				_isVolleyReady = true;
				_nonAttacksSinceVolley = 0;
				Status = RelicStatus.Active;
				Flash();
			}

			InvokeDisplayAmountChanged();
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_inCombat = false;
		_isVolleyReady = true;
		_nonAttacksSinceVolley = 0;
		_consumingVolleyCard = null;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
