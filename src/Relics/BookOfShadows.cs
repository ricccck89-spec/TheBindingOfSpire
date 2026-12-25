using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BookOfShadows : IChargeableRelic, IClickableRelic
{
	private int _bonusDrawNextTurn;
	private int _bonusDrawThisTurn;
	private bool _isReflecting;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	public bool IsActive => Status == RelicStatus.Active;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new IntVar("ReflectDamage", 6m),
		new IntVar("MaxBonusDraw", 2m)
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

	public BookOfShadows()
	{
		_currentCharge = 4;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (eventMouseButton.Pressed && Activated && CombatManager.Instance.IsInProgress)
		{
			ConsumeCharge();
			Status = RelicStatus.Active;
			_bonusDrawNextTurn = 0;
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOOK_OF_SHADOWS, 0.72f);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOOK_OF_SHADOWS_SIGIL, 0.55f);
			CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
		}
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		Status = RelicStatus.Normal;
		_bonusDrawNextTurn = 0;
		_bonusDrawThisTurn = 0;
		_isReflecting = false;
		CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Player)
		{
			if (Status == RelicStatus.Active)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOOK_OF_SHADOWS_END, 0.7f);
				Status = RelicStatus.Normal;
				CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
			}

			_bonusDrawThisTurn = _bonusDrawNextTurn;
			_bonusDrawNextTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player == Owner && _bonusDrawThisTurn > 0)
		{
			return count + _bonusDrawThisTurn;
		}
		return count;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_bonusDrawThisTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		Status = RelicStatus.Normal;
		_bonusDrawNextTurn = 0;
		_bonusDrawThisTurn = 0;
		_isReflecting = false;
		CharacterCostumeOverlay.RefreshPlayerVisuals(Owner);
	}

	public override decimal ModifyHpLostAfterOsty(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		if (target != Owner.Creature || Status != RelicStatus.Active)
		{
			return amount;
		}

		return IsEnemyAttackDamage(dealer, props) ? 0m : amount;
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (_isReflecting
			|| !CombatManager.Instance.IsInProgress
			|| Status != RelicStatus.Active
			|| target != Owner.Creature
			|| !IsEnemyAttackDamage(dealer, props))
		{
			return;
		}

		_isReflecting = true;
		try
		{
			int maxBonusDraw = DynamicVars["MaxBonusDraw"].IntValue;
			if (_bonusDrawNextTurn < maxBonusDraw)
			{
				_bonusDrawNextTurn++;
			}

			if (dealer != null && dealer.IsAlive)
			{
				Flash(new Creature[] { dealer });
				await CreatureCmd.Damage(
					choiceContext,
					dealer,
					DynamicVars["ReflectDamage"].BaseValue,
					ValueProp.Unblockable | ValueProp.Unpowered,
					Owner.Creature);
			}
			else
			{
				Flash();
			}
		}
		finally
		{
			_isReflecting = false;
		}
	}

	private bool IsEnemyAttackDamage(Creature? dealer, ValueProp props)
	{
		if (dealer == null || dealer == Owner.Creature || !dealer.IsEnemy)
		{
			return false;
		}
		if (props.HasFlag(ValueProp.Unpowered) || props.HasFlag(ValueProp.Unblockable))
		{
			return false;
		}
		return true;
	}
}
