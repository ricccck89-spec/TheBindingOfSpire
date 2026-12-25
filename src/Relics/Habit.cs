using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Habit : RelicModel
{
	private int _chargesGrantedThisTurn;
	private bool _fallbackQueuedThisTurn;
	private bool _grantFallbackNextTurn;
	private bool _firstHpLossDiscountUsedThisCombat;
	private bool _pendingHandDiscountNextTurn;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Charge", 1m),
		new IntVar("MaxChargesPerTurn", 2m),
		new IntVar("FallbackEnergy", 1m),
		new IntVar("FallbackBlock", 4m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	public override Task BeforeCombatStart()
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		_chargesGrantedThisTurn = 0;
		_fallbackQueuedThisTurn = false;

		if (_grantFallbackNextTurn)
		{
			_grantFallbackNextTurn = false;
			Flash();
			await PlayerCmd.GainEnergy(DynamicVars["FallbackEnergy"].BaseValue, Owner);
			await CreatureCmd.GainBlock(Owner.Creature, DynamicVars["FallbackBlock"].BaseValue, ValueProp.Unpowered, null);
		}
	}

	public override Task AfterPlayerTurnStartLate(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || !_pendingHandDiscountNextTurn)
		{
			return Task.CompletedTask;
		}

		_pendingHandDiscountNextTurn = false;
		TryDiscountRandomHandCard();
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress
			|| target != Owner?.Creature
			|| result.UnblockedDamage <= 0)
		{
			return Task.CompletedTask;
		}

		// 1. 优先为距满缺口最小的充能遗物 +1 充能（每回合上限 2 次）；若无未满充能遗物则下回合 +1 能量与 4 格挡（每回合限 1 次）
		IChargeableRelic? bestRelic = FindClosestToFullChargeableRelic();
		if (bestRelic != null)
		{
			if (_chargesGrantedThisTurn < DynamicVars["MaxChargesPerTurn"].IntValue)
			{
				_chargesGrantedThisTurn++;
				int chargeBefore = bestRelic.CurrentCharge;
				bestRelic.IncreaseCharge(DynamicVars["Charge"].IntValue);
				if (bestRelic.CurrentCharge > chargeBefore)
				{
					Flash();
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.65f);
				}
			}
		}
		else if (!_fallbackQueuedThisTurn)
		{
			_fallbackQueuedThisTurn = true;
			_grantFallbackNextTurn = true;
			Flash();
		}

		// 2. 每战首次失血：随机使 1 张手牌本回合耗能 -1（若在敌方回合空手时触发，延迟至下回合起手生效）
		if (!_firstHpLossDiscountUsedThisCombat)
		{
			_firstHpLossDiscountUsedThisCombat = true;
			if (!TryDiscountRandomHandCard())
			{
				_pendingHandDiscountNextTurn = true;
			}
		}

		return Task.CompletedTask;
	}

	private IChargeableRelic? FindClosestToFullChargeableRelic()
	{
		IChargeableRelic? best = null;
		int smallestDeficit = int.MaxValue;

		foreach (RelicModel relic in Owner.Relics)
		{
			if (relic is not IChargeableRelic chargeableRelic)
			{
				continue;
			}

			int maxCharge = (int)chargeableRelic.DynamicVars["Charge"].PreviewValue;
			int deficit = maxCharge - chargeableRelic.CurrentCharge;
			if (deficit > 0 && deficit < smallestDeficit)
			{
				smallestDeficit = deficit;
				best = chargeableRelic;
			}
		}

		return best;
	}

	private bool TryDiscountRandomHandCard()
	{
		IReadOnlyList<CardModel>? handCards = Owner?.PlayerCombatState?.Hand?.Cards;
		if (handCards == null || handCards.Count == 0)
		{
			return false;
		}

		List<CardModel> candidates = handCards
			.Where(card => !card.EnergyCost.CostsX && card.EnergyCost.GetResolved() > 0)
			.ToList();
		if (candidates.Count == 0)
		{
			return false;
		}

		CardModel chosen = candidates[Owner.RunState.Rng.CombatCardSelection.NextInt(candidates.Count)];
		chosen.EnergyCost.AddThisTurn(-1, reduceOnly: true);
		Flash();
		return true;
	}

	private void ResetCombatState()
	{
		_chargesGrantedThisTurn = 0;
		_fallbackQueuedThisTurn = false;
		_grantFallbackNextTurn = false;
		_firstHpLossDiscountUsedThisCombat = false;
		_pendingHandDiscountNextTurn = false;
	}
}
