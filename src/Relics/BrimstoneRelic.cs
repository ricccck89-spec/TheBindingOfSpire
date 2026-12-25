using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Cards;

namespace BindingOfTheSpire.Relics;

public class BrimstoneRelic : RelicModel
{
	private const int AttacksPerCharge = 4;
	private const int BaseRepeat = 7;
	private const int BonusRepeatStep = 2;
	private const int MaxBonusRepeat = 6;
	private const decimal BlockShredAmount = 6m;

	private int _attackCounter;
	private int _brimstonesPlayedThisCombat;
	private bool _generatedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 400;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _attackCounter;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BrimstoneCard>(),
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	public override Task BeforeCombatStart()
	{
		_attackCounter = 0;
		_brimstonesPlayedThisCombat = 0;
		_generatedThisTurn = false;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner.Creature.Side)
		{
			_generatedThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override async Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card is not BrimstoneCard || cardPlay.Card.Owner != Owner)
		{
			return;
		}

		ICombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		List<Creature> blockedEnemies = combatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && enemy.Block > 0)
			.ToList();
		if (blockedEnemies.Count == 0)
		{
			return;
		}

		Flash();
		foreach (Creature enemy in blockedEnemies)
		{
			decimal shred = Math.Min(BlockShredAmount, enemy.Block);
			await CreatureCmd.LoseBlock(new ThrowingPlayerChoiceContext(), enemy, shred, Owner.Creature);
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner)
		{
			return;
		}

		if (cardPlay.Card is BrimstoneCard)
		{
			_brimstonesPlayedThisCombat++;
			return;
		}

		if (cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		if (_generatedThisTurn)
		{
			if (_attackCounter < AttacksPerCharge - 1)
			{
				_attackCounter++;
				InvokeDisplayAmountChanged();
			}
			return;
		}

		_attackCounter++;
		if (_attackCounter < AttacksPerCharge)
		{
			InvokeDisplayAmountChanged();
			return;
		}

		_attackCounter = 0;
		_generatedThisTurn = true;
		InvokeDisplayAmountChanged();

		ICombatState? combatState = Owner.Creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		Flash();
		BrimstoneCard card = combatState.CreateCard<BrimstoneCard>(Owner);
		card.EnergyCost.SetThisCombat(1);
		int bonusRepeat = Math.Min(MaxBonusRepeat, _brimstonesPlayedThisCombat * BonusRepeatStep);
		card.DynamicVars.Repeat.BaseValue = BaseRepeat + bonusRepeat;
		await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, Owner);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_attackCounter = 0;
		_brimstonesPlayedThisCombat = 0;
		_generatedThisTurn = false;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
