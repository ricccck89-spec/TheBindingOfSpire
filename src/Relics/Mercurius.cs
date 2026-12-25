using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Mercurius : RelicModel, IClickableRelic
{
	private const int FourthCardThreshold = 4;
	private const decimal FourthCardBlock = 4m;
	private const int MaxShuffleBack = 2;
	private const int DoorEscapeDrawCount = 3;

	private bool _firstTurnDrawPending;
	private int _cardsPlayedThisTurn;
	private bool _doorEscapeUsedThisCombat;
	private bool _evadeNextEnemyAttackThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public bool Activated => CombatManager.Instance.IsInProgress && !_doorEscapeUsedThisCombat;

	public override bool ShowCounter => CombatManager.Instance.IsInProgress;

	public override int DisplayAmount => _doorEscapeUsedThisCombat ? 0 : 1;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new EnergyVar(1),
		new CardsVar(2),
		new BlockVar(FourthCardBlock, ValueProp.Unpowered)
	];

	public override Task BeforeCombatStart()
	{
		_firstTurnDrawPending = true;
		_cardsPlayedThisTurn = 0;
		_doorEscapeUsedThisCombat = false;
		_evadeNextEnemyAttackThisTurn = false;
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player == Owner && _firstTurnDrawPending)
		{
			return count + DynamicVars.Cards.BaseValue;
		}

		return count;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		_cardsPlayedThisTurn = 0;
		_evadeNextEnemyAttackThisTurn = false;

		if (_firstTurnDrawPending)
		{
			_firstTurnDrawPending = false;
			Flash();
			await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
		}
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Owner != Owner
			|| !cardPlay.IsFirstInSeries)
		{
			return;
		}

		_cardsPlayedThisTurn++;
		if (_cardsPlayedThisTurn == FourthCardThreshold)
		{
			Flash();
			await CardPileCmd.Draw(choiceContext, 1m, Owner);
			await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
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

		_doorEscapeUsedThisCombat = true;
		_evadeNextEnemyAttackThisTurn = true;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		Flash();

		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner.Creature,
			"MercuriusDoor",
			new Color(0.70f, 0.90f, 1.0f, 0.72f),
			maxScale: 2.6f,
			duration: 0.42f,
			AudioClipIds.SFX_DOOR_HEAVY_OPEN,
			0.55f);

		int handCount = Owner.PlayerCombatState.Hand.Cards.Count;
		if (handCount > 0)
		{
			int maxPick = Math.Min(MaxShuffleBack, handCount);
			CardSelectorPrefs prefs = new(new LocString("relics", "MERCURIUS.selectionScreenPrompt"), 0, maxPick);
			IEnumerable<CardModel> selected = await CardSelectCmd.FromHand(
				context: playerChoiceContext,
				player: Owner,
				prefs: prefs,
				filter: _ => true,
				source: this);

			List<CardModel> toShuffle = selected.ToList();
			if (toShuffle.Count > 0)
			{
				await CardPileCmd.Add(toShuffle, PileType.Draw, CardPilePosition.Random);
			}
		}

		await CardPileCmd.Draw(playerChoiceContext, DoorEscapeDrawCount, Owner);
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (_evadeNextEnemyAttackThisTurn
			&& target == Owner?.Creature
			&& dealer != null
			&& dealer.Side != Owner.Creature.Side
			&& !props.HasFlag(ValueProp.Unpowered))
		{
			return 0m;
		}

		return 1m;
	}

	public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_evadeNextEnemyAttackThisTurn
			&& Owner?.Creature != null
			&& command.Attacker != null
			&& command.Attacker.Side != Owner.Creature.Side
			&& !command.DamageProps.HasFlag(ValueProp.Unpowered)
			&& command.Results.Any(list => list.Any(r => r.Receiver == Owner.Creature)))
		{
			_evadeNextEnemyAttackThisTurn = false;
			Flash();
			IsaacAttackVfx.PlayShieldBlockSpark(Owner.Creature);
		}

		return Task.CompletedTask;
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			_evadeNextEnemyAttackThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_firstTurnDrawPending = false;
		_cardsPlayedThisTurn = 0;
		_doorEscapeUsedThisCombat = false;
		_evadeNextEnemyAttackThisTurn = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
