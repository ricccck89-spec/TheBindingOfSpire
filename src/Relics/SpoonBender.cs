using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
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

namespace BindingOfTheSpire.Relics;

public class SpoonBender : RelicModel
{
	private bool _firstAttackAvailable;

	private bool _applyingFirstAttack;

	private bool _redirectToLowestHp;

	private CardPlay? _firstAttackCardPlay;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new DamageVar("DamageBonus", 4m, ValueProp.Move) };

	public override Task AfterObtained()
	{
		if (CombatManager.Instance.IsInProgress)
		{
			_firstAttackAvailable = true;
			base.Status = RelicStatus.Active;
		}
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_firstAttackAvailable = true;
			_applyingFirstAttack = false;
			_redirectToLowestHp = false;
			_firstAttackCardPlay = null;
			base.Status = RelicStatus.Active;
		}
		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay.Card.Owner == base.Owner && CombatManager.Instance.IsInProgress && cardPlay.Card.Type == CardType.Attack && _firstAttackAvailable)
		{
			_firstAttackAvailable = false;
			_applyingFirstAttack = true;
			_firstAttackCardPlay = cardPlay;
			_redirectToLowestHp = cardPlay.Card.TargetType == TargetType.AnyEnemy || cardPlay.Card.TargetType == TargetType.RandomEnemy;
			base.Status = RelicStatus.Normal;
			Flash();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (_applyingFirstAttack && cardPlay == _firstAttackCardPlay)
		{
			_applyingFirstAttack = false;
			_redirectToLowestHp = false;
			_firstAttackCardPlay = null;
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom _)
	{
		_firstAttackAvailable = false;
		_applyingFirstAttack = false;
		_redirectToLowestHp = false;
		_firstAttackCardPlay = null;
		base.Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner.Creature || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 0m;
		}
		if (_firstAttackAvailable || (_applyingFirstAttack && (cardPlay == null || cardPlay == _firstAttackCardPlay)))
		{
			return base.DynamicVars["DamageBonus"].BaseValue;
		}
		return 0m;
	}

	public override Task BeforeAttack(AttackCommand command)
	{
		if (!_redirectToLowestHp
			|| command.Attacker != base.Owner.Creature
			|| command.ModelSource is not CardModel card
			|| card.Type != CardType.Attack
			|| (command.CardPlay != null && _firstAttackCardPlay != null && command.CardPlay != _firstAttackCardPlay)
			|| (!command.IsSingleTargeted && !command.IsRandomlyTargeted))
		{
			return Task.CompletedTask;
		}
		ICombatState? combatState = base.Owner.Creature.CombatState;
		if (combatState == null)
		{
			return Task.CompletedTask;
		}
		Creature? lowestHpEnemy = combatState.HittableEnemies.OrderBy((Creature e) => e.CurrentHp).FirstOrDefault();
		if (lowestHpEnemy != null)
		{
			AccessTools.Field(typeof(AttackCommand), "_singleTarget")?.SetValue(command, lowestHpEnemy);
			if (command.IsRandomlyTargeted)
			{
				AccessTools.PropertySetter(typeof(AttackCommand), "IsRandomlyTargeted")?.Invoke(command, new object[] { false });
				AccessTools.Field(typeof(AttackCommand), "_combatState")?.SetValue(command, null);
				AccessTools.PropertySetter(typeof(AttackCommand), "TargetSide")?.Invoke(command, new object[] { lowestHpEnemy.Side });
			}
		}
		return Task.CompletedTask;
	}
}
