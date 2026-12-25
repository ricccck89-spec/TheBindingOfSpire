using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GoldenRazor : RelicModel, IClickableRelic
{
	public const int PickupGold = 25;
	public const int BaseGoldCost = 10;
	public const int CostStep = 5;
	public const int MaxUsesPerTurn = 3;
	public const int TempStrengthPerUse = 3;
	public const int BonusPiercingDamagePerUse = 5;

	private bool _inCombat;
	private int _usesThisCombat;
	private int _usesThisTurn;
	private int _tempStrengthAppliedThisTurn;
	private int _pendingAttackPiercingBonus;
	private CardModel? _activeBonusCard;
	private int _activeBonusAmount;
	private readonly HashSet<Creature> _bonusHitTargets = [];
	private bool _applyingBonusDamage;

	public override RelicRarity Rarity => RelicRarity.Common;

	public override bool HasUponPickupEffect => true;

	public TargetType TargetType => TargetType.Self;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public override bool ShowCounter => _inCombat;

	public override int DisplayAmount => Math.Max(0, MaxUsesPerTurn - _usesThisTurn);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("PickupGold", PickupGold),
		new IntVar("Cost", BaseGoldCost),
		new IntVar("CostStep", CostStep),
		new IntVar("MaxUses", MaxUsesPerTurn),
		new PowerVar<StrengthPower>(TempStrengthPerUse),
		new DamageVar(BonusPiercingDamagePerUse, ValueProp.Unblockable | ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	public int GetCurrentCost() => BaseGoldCost + _usesThisCombat * CostStep;

	public bool CanUseNow =>
		_inCombat
		&& _usesThisTurn < MaxUsesPerTurn
		&& Owner != null
		&& Owner.Gold >= GetCurrentCost();

	public bool Activated
	{
		get => CanUseNow;
		private set
		{
			_inCombat = value;
			if (value)
			{
				_usesThisTurn = 0;
			}
		}
	}

	public void PrepareForExternalTrigger()
	{
		_inCombat = true;
		_usesThisTurn = 0;
		SyncVars();
	}

	private void SyncVars()
	{
		if (DynamicVars.ContainsKey("Cost"))
		{
			DynamicVars["Cost"].BaseValue = GetCurrentCost();
		}
		InvokeDisplayAmountChanged();
	}

	public override Task AfterObtained()
	{
		Flash();
		return PlayerCmd.GainGold(PickupGold, Owner);
	}

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_usesThisCombat = 0;
		_usesThisTurn = 0;
		_tempStrengthAppliedThisTurn = 0;
		_pendingAttackPiercingBonus = 0;
		_activeBonusCard = null;
		_activeBonusAmount = 0;
		_bonusHitTargets.Clear();
		_applyingBonusDamage = false;
		SyncVars();
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side == CombatSide.Player)
		{
			_usesThisTurn = 0;
			_tempStrengthAppliedThisTurn = 0;
			_pendingAttackPiercingBonus = 0;
			_activeBonusCard = null;
			_activeBonusAmount = 0;
			_bonusHitTargets.Clear();
			SyncVars();
		}
		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || Owner?.Creature == null)
		{
			return;
		}

		bool isOwnedInstance = Owner.Relics.Contains(this);
		if (!isOwnedInstance && CombatManager.Instance.IsInProgress)
		{
			_inCombat = true;
		}

		if (!CanUseNow)
		{
			return;
		}

		int cost = GetCurrentCost();
		_usesThisCombat++;
		_usesThisTurn++;
		SyncVars();

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_CASH_REGISTER, 0.72f);
		await PlayerCmd.LoseGold(cost, Owner);

		if (isOwnedInstance)
		{
			_tempStrengthAppliedThisTurn += TempStrengthPerUse;
			_pendingAttackPiercingBonus += BonusPiercingDamagePerUse;
			await PowerCmd.Apply<StrengthPower>(playerChoiceContext, Owner.Creature, TempStrengthPerUse, Owner.Creature, null);
		}
		else
		{
			// Fallback when invoked as an absorbed/replayed temporary instance outside Owner.Relics
			await ConsumableHelpers.ApplyTemporaryStatsAsync(playerChoiceContext, Owner.Creature, 1, TempStrengthPerUse, 0);
			Creature? victim = Owner.Creature.CombatState?.HittableEnemies
				.Where(e => e.IsAlive)
				.OrderBy(e => e.CurrentHp)
				.FirstOrDefault();
			if (victim != null)
			{
				await CreatureCmd.Damage(playerChoiceContext, victim, BonusPiercingDamagePerUse, ValueProp.Unblockable | ValueProp.Unpowered, Owner.Creature);
			}
		}
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (_applyingBonusDamage
			|| dealer != Owner?.Creature
			|| cardSource == null
			|| cardSource.Type != CardType.Attack
			|| target == null
			|| !target.IsEnemy)
		{
			return;
		}

		if (_activeBonusCard == null)
		{
			if (_pendingAttackPiercingBonus <= 0)
			{
				return;
			}
			_activeBonusCard = cardSource;
			_activeBonusAmount = _pendingAttackPiercingBonus;
			_pendingAttackPiercingBonus = 0;
			_bonusHitTargets.Clear();
		}

		if (_activeBonusCard != cardSource || _activeBonusAmount <= 0 || !_bonusHitTargets.Add(target))
		{
			return;
		}

		if (!target.IsAlive)
		{
			return;
		}

		_applyingBonusDamage = true;
		try
		{
			Flash();
			IsaacAttackVfx.PlayCoinShower(target, 3);
			await CreatureCmd.Damage(
				choiceContext,
				target,
				_activeBonusAmount,
				ValueProp.Unblockable | ValueProp.Unpowered,
				Owner.Creature);
		}
		finally
		{
			_applyingBonusDamage = false;
		}
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_activeBonusCard != null && cardPlay?.Card == _activeBonusCard)
		{
			_activeBonusCard = null;
			_activeBonusAmount = 0;
			_bonusHitTargets.Clear();
		}
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != CombatSide.Player)
		{
			return;
		}

		if (_tempStrengthAppliedThisTurn > 0 && Owner?.Creature != null && Owner.Creature.IsAlive)
		{
			int toRevert = _tempStrengthAppliedThisTurn;
			_tempStrengthAppliedThisTurn = 0;
			await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, -toRevert, Owner.Creature, null);
		}

		_pendingAttackPiercingBonus = 0;
		_activeBonusCard = null;
		_activeBonusAmount = 0;
		_bonusHitTargets.Clear();
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_inCombat = false;
		_usesThisCombat = 0;
		_usesThisTurn = 0;
		_tempStrengthAppliedThisTurn = 0;
		_pendingAttackPiercingBonus = 0;
		_activeBonusCard = null;
		_activeBonusAmount = 0;
		_bonusHitTargets.Clear();
		_applyingBonusDamage = false;
		SyncVars();
		return Task.CompletedTask;
	}
}
