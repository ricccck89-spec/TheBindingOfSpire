using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class UnicornStump : RelicModel
{
	private bool _playedAnyCardThisTurn;
	private bool _playedAttackThisTurn;
	private bool _halfDamageAndReflectActive;
	private bool _fullImmunityActive;
	private bool _fullImmunityUsedThisCombat;
	private bool _firstTriggerEnergyAwarded;
	private bool _grantEnergyNextTurn;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("DamageReducePct", 50m),
		new IntVar("BaseReflect", 10m),
		new IntVar("BlockReflectPct", 25m),
		new IntVar("MaxReflectBonus", 15m),
		new IntVar("BonusEnergy", 1m)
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

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		_playedAnyCardThisTurn = false;
		_playedAttackThisTurn = false;
		_halfDamageAndReflectActive = false;
		_fullImmunityActive = false;
		Status = RelicStatus.Active;

		if (_grantEnergyNextTurn)
		{
			_grantEnergyNextTurn = false;
			Flash();
			await PlayerCmd.GainEnergy(DynamicVars["BonusEnergy"].BaseValue, Owner);
		}
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner)
		{
			return Task.CompletedTask;
		}

		_playedAnyCardThisTurn = true;
		if (cardPlay.Card.Type == CardType.Attack)
		{
			_playedAttackThisTurn = true;
			Status = RelicStatus.Normal;
		}

		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Enemy)
		{
			if (!_playedAttackThisTurn)
			{
				_halfDamageAndReflectActive = true;
				if (!_playedAnyCardThisTurn && !_fullImmunityUsedThisCombat)
				{
					_fullImmunityActive = true;
					_fullImmunityUsedThisCombat = true;
				}

				if (!_firstTriggerEnergyAwarded)
				{
					_firstTriggerEnergyAwarded = true;
					_grantEnergyNextTurn = true;
				}

				Status = RelicStatus.Active;
				Flash();
			}
			else
			{
				_halfDamageAndReflectActive = false;
				_fullImmunityActive = false;
				Status = RelicStatus.Normal;
			}
		}

		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (target == Owner?.Creature
			&& _halfDamageAndReflectActive
			&& dealer != null
			&& dealer.IsEnemy
			&& !props.HasFlag(ValueProp.Unpowered))
		{
			return 0.5m;
		}

		return 1m;
	}

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		if (target == Owner?.Creature
			&& _fullImmunityActive
			&& (props & ValueProp.Unblockable) == 0)
		{
			return 0m;
		}

		return amount;
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress
			|| !_halfDamageAndReflectActive
			|| target != Owner?.Creature
			|| dealer == null
			|| !dealer.IsEnemy
			|| !dealer.IsAlive
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		int effectiveBlock = Owner.Creature.Block + result.BlockedDamage;
		int blockBonus = Math.Min(
			DynamicVars["MaxReflectBonus"].IntValue,
			(int)Math.Floor(effectiveBlock * (DynamicVars["BlockReflectPct"].BaseValue / 100m)));
		int reflectDamage = DynamicVars["BaseReflect"].IntValue + blockBonus;

		if (reflectDamage > 0)
		{
			Flash([dealer]);
			await CreatureCmd.Damage(choiceContext, dealer, reflectDamage, ValueProp.Unpowered, Owner.Creature, null, null);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	private void ResetCombatState()
	{
		_playedAnyCardThisTurn = false;
		_playedAttackThisTurn = false;
		_halfDamageAndReflectActive = false;
		_fullImmunityActive = false;
		_fullImmunityUsedThisCombat = false;
		_firstTriggerEnergyAwarded = false;
		_grantEnergyNextTurn = false;
		Status = RelicStatus.Normal;
	}
}
