using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BlankCard : IChargeableRelic, IClickableRelic
{
	private readonly List<CardModel> _pendingNextTurnEchoes = new();

	public override RelicRarity Rarity => RelicRarity.Rare;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromKeyword(CardKeyword.Exhaust),
		HoverTipFactory.FromKeyword(CardKeyword.Ethereal)
	];

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("UprightRefund", 1m)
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

	public BlankCard()
	{
		_currentCharge = 4;
	}

	public override Task BeforeCombatStart()
	{
		_pendingNextTurnEchoes.Clear();
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		_pendingNextTurnEchoes.Clear();
		await base.AfterCombatEnd(room);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || _pendingNextTurnEchoes.Count == 0 || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		List<CardModel> echoes = new(_pendingNextTurnEchoes);
		_pendingNextTurnEchoes.Clear();
		Flash();

		foreach (CardModel echo in echoes)
		{
			await CardPileCmd.AddGeneratedCardToCombat(echo, PileType.Hand, Owner);
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		// 优先尝试免消耗复现玩家药水栏中第一张可用的以撒塔罗/卡牌消耗品（严守 _mimicDepth 防递归）
		if (!ConsumableHelpers.IsInsideMimic)
		{
			IsaacConsumable? mimicCandidate = FindFirstMimicableCardOrTarot();
			if (mimicCandidate != null)
			{
				ConsumableDefinition? def = ConsumableRegistry.GetDefinition(mimicCandidate.GetType());
				if (def != null)
				{
					Creature? target = ResolveMimicTarget(mimicCandidate);
					bool mimicked = await ConsumableHelpers.TryExecuteMimicConsumableAsync(
						playerChoiceContext,
						Owner,
						target,
						def,
						playVoiceover: true);

					if (mimicked)
					{
						ConsumeCharge();
						RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.TAROT_CARD_USE, 0.72f);

						if (mimicCandidate.Category == ConsumableCategory.Tarot && !mimicCandidate.IsReversed)
						{
							IncreaseCharge(DynamicVars["UprightRefund"].IntValue);
						}
						return;
					}
				}
			}
		}

		// 无可用以撒卡牌/塔罗消耗品时：仅在战斗中手牌非空时触发手牌减费 + 下回合延迟回响
		if (!CombatManager.Instance.IsInProgress || !PileType.Hand.GetPile(Owner).Cards.Any())
		{
			return;
		}

		CardSelectorPrefs prefs = new(new LocString("relics", "BLANK_CARD.selectionScreenPrompt"), 1);
		IEnumerable<CardModel> selection = await CardSelectCmd.FromHand(
			context: playerChoiceContext,
			player: Owner,
			prefs: prefs,
			filter: _ => true,
			source: this);

		CardModel? selectedCard = selection.FirstOrDefault();
		if (selectedCard == null)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.TAROT_CARD_USE, 0.72f);

		selectedCard.EnergyCost.AddThisTurn(-1);

		CardModel echo = selectedCard.CreateClone();
		if (!echo.Keywords.Contains(CardKeyword.Exhaust))
		{
			echo.AddKeyword(CardKeyword.Exhaust);
		}
		if (!echo.Keywords.Contains(CardKeyword.Ethereal))
		{
			echo.AddKeyword(CardKeyword.Ethereal);
		}
		_pendingNextTurnEchoes.Add(echo);
	}

	private IsaacConsumable? FindFirstMimicableCardOrTarot()
	{
		if (Owner?.PotionSlots == null)
		{
			return null;
		}

		foreach (PotionModel? slot in Owner.PotionSlots)
		{
			if (slot is not IsaacConsumable consumable)
			{
				continue;
			}
			if (consumable.Category != ConsumableCategory.Tarot && consumable.Category != ConsumableCategory.Card)
			{
				continue;
			}
			if (consumable.ExcludeFromRandomMimic
				|| consumable.Id.Entry == "ISAAC_CARD_QUESTION_MARK"
				|| consumable.Id.Entry == "ISAAC_CARD_WILD_CARD")
			{
				continue;
			}
			if (consumable.CanMimicExecuteInCurrentState())
			{
				return consumable;
			}
		}

		return null;
	}

	private Creature? ResolveMimicTarget(IsaacConsumable consumable)
	{
		if (consumable.TargetType == TargetType.AnyEnemy)
		{
			List<Creature> alive = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
			if (alive.Count > 0)
			{
				return ConsumableHelpers.GetDeterministicRng(Owner).NextItem(alive);
			}
			return null;
		}

		return Owner.Creature;
	}
}
