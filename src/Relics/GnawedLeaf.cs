using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GnawedLeaf : RelicModel
{
	private const decimal ReflectDamage = 6m;
	private const int CooldownTurns = 2;

	private static readonly Color StatueTint = new Color(0.62f, 0.62f, 0.66f, 1f);

	private bool _inCombat;
	private bool _cardPlayedThisTurn;
	private bool _isStatueActive;
	private int _cooldownRemaining;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override bool ShowCounter => _inCombat && _cooldownRemaining > 0;

	public override int DisplayAmount => _cooldownRemaining;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("ReflectDamage", ReflectDamage),
		new IntVar("Cooldown", CooldownTurns)
	];

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_cardPlayedThisTurn = false;
		_isStatueActive = false;
		_cooldownRemaining = 0;
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return Task.CompletedTask;
		}

		if (_isStatueActive)
		{
			_isStatueActive = false;
			ApplyStatueVisual(Owner.Creature, active: false);
			_cooldownRemaining = DynamicVars["Cooldown"].IntValue;
		}
		else if (_cooldownRemaining > 0)
		{
			_cooldownRemaining--;
		}

		_cardPlayedThisTurn = false;
		Status = _cooldownRemaining == 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == Owner && CombatManager.Instance.IsInProgress)
		{
			_cardPlayedThisTurn = true;
			if (!_isStatueActive)
			{
				Status = RelicStatus.Normal;
			}
		}

		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side == CombatSide.Player
			&& !_cardPlayedThisTurn
			&& _cooldownRemaining <= 0
			&& Owner?.Creature is { IsAlive: true })
		{
			_isStatueActive = true;
			Status = RelicStatus.Active;
			Flash([Owner.Creature]);
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_GNAWEDLEAF_STONE, 0.72f);
			ApplyStatueVisual(Owner.Creature, active: true);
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
		if (_isStatueActive
			&& target == Owner?.Creature
			&& dealer != null
			&& dealer != Owner.Creature
			&& !props.HasFlag(ValueProp.Unblockable)
			&& props.IsPoweredAttack())
		{
			return 0m;
		}

		return 1m;
	}

	public override decimal ModifyHpLostAfterOsty(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		if (_isStatueActive
			&& target == Owner?.Creature
			&& dealer != null
			&& dealer != Owner.Creature
			&& !props.HasFlag(ValueProp.Unblockable)
			&& props.IsPoweredAttack())
		{
			return 0m;
		}

		return amount;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (!_isStatueActive
			|| Owner?.Creature == null
			|| !Owner.Creature.IsAlive
			|| command?.Attacker == null
			|| !command.Attacker.IsEnemy
			|| !command.Attacker.IsAlive
			|| !command.DamageProps.IsPoweredAttack()
			|| command.Results == null)
		{
			return;
		}

		int hitsOnOwner = 0;
		foreach (IEnumerable<DamageResult> wave in command.Results)
		{
			if (wave == null)
			{
				continue;
			}

			foreach (DamageResult result in wave)
			{
				if (result.Receiver == Owner.Creature)
				{
					hitsOnOwner++;
				}
			}
		}

		if (hitsOnOwner <= 0)
		{
			return;
		}

		decimal reflect = DynamicVars["ReflectDamage"].BaseValue;
		for (int i = 0; i < hitsOnOwner && command.Attacker.IsAlive; i++)
		{
			Flash([command.Attacker]);
			IsaacAttackVfx.PlayShieldBlockSpark(Owner.Creature);
			await CreatureCmd.Damage(
				choiceContext,
				command.Attacker,
				reflect,
				ValueProp.Unpowered | ValueProp.Unblockable,
				Owner.Creature);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		if (_isStatueActive && Owner?.Creature != null)
		{
			ApplyStatueVisual(Owner.Creature, active: false);
		}

		_inCombat = false;
		_cardPlayedThisTurn = false;
		_isStatueActive = false;
		_cooldownRemaining = 0;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	private static void ApplyStatueVisual(Creature? creature, bool active)
	{
		if (creature == null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node) && node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			node.Visuals.Modulate = active ? StatueTint : Colors.White;
		}
	}
}
