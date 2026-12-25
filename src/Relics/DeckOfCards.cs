using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Extensions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Entities.Cards;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class DeckOfCards : IChargeableRelic, IClickableRelic
{
	private bool _refundedThisCombat;

	public override RelicRarity Rarity => RelicRarity.Common;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("TarotRefund", 1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromKeyword(CardKeyword.Retain)
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public DeckOfCards()
	{
		_currentCharge = 4;
	}

	public override Task BeforeCombatStart()
	{
		_refundedThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		_refundedThisCombat = false;
		await base.AfterCombatEnd(room);
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_refundedThisCombat || cardPlay.Card == null || cardPlay.Card.Owner != Owner)
		{
			return Task.CompletedTask;
		}

		if (IsTarotCard(cardPlay.Card))
		{
			_refundedThisCombat = true;
			Flash();
			IncreaseCharge(DynamicVars["TarotRefund"].IntValue);
		}

		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		ICombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		List<CardModel> uprightPool = TarotCards.All
			.Where(card => card.IsAllowedInRun(Owner.RunState))
			.ToList();
		List<CardModel> reversedPool = InvertedArcanaCatalog.All
			.Where(card => card.IsAllowedInRun(Owner.RunState))
			.ToList();

		if (uprightPool.Count == 0 && reversedPool.Count == 0)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.TAROT_CARD_USE, 0.72f);

		List<CardModel> options = new(3);

		// 固定 2 张正位塔罗 + 1 张逆位塔罗（使用 CombatCardSelection 保证联机确定性）
		List<CardModel> pickedUpright = uprightPool
			.UnstableShuffle(Owner.RunState.Rng.CombatCardSelection)
			.Take(2)
			.ToList();
		foreach (CardModel canonical in pickedUpright)
		{
			options.Add(PrepareTarotOption(combatState, canonical));
		}

		if (reversedPool.Count > 0)
		{
			CardModel? reversedCanonical = Owner.RunState.Rng.CombatCardSelection.NextItem(reversedPool);
			if (reversedCanonical != null)
			{
				options.Add(PrepareTarotOption(combatState, reversedCanonical));
			}
		}

		if (options.Count == 0)
		{
			return;
		}

		CardModel? chosen = await CardSelectCmd.FromChooseACardScreen(
			context: playerChoiceContext,
			cards: options,
			player: Owner,
			canSkip: false);

		chosen ??= options[0];
		await CardPileCmd.AddGeneratedCardToCombat(chosen, PileType.Hand, Owner);
	}

	private CardModel PrepareTarotOption(ICombatState combatState, CardModel canonical)
	{
		CardModel card = combatState.CreateCard(canonical, Owner);
		if (!card.Keywords.Contains(CardKeyword.Retain))
		{
			card.AddKeyword(CardKeyword.Retain);
		}
		card.EnergyCost.AddThisTurn(-1);
		return card;
	}

	private static bool IsTarotCard(CardModel card)
	{
		return TarotCards.All.Any(t => t.Id.Equals(card.Id))
			|| InvertedArcanaCatalog.All.Any(t => t.Id.Equals(card.Id));
	}
}
