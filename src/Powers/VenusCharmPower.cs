using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Venus charm debuff: intercepts an enemy's attack against players.
/// If other enemies live, redirects the attack as piercing damage (capped at 30) to a random ally.
/// If fighting solo, deals 8 piercing recoil damage + 2 Weak to self and grants 6 Block to the applier.
/// </summary>
public class VenusCharmPower : PowerModel
{
	public const decimal MaxRedirectDamage = 30m;
	public const decimal SoloRecoilDamage = 8m;
	public const decimal SoloWeakStacks = 2m;
	public const decimal SoloPlayerBlock = 6m;

	private AttackCommand? _interceptedCommand;
	private Creature? _capturedPrimaryTarget;
	private decimal _capturedDamage;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxAllyDamage", MaxRedirectDamage),
		new IntVar("SelfRecoil", SoloRecoilDamage),
		new PowerVar<WeakPower>(SoloWeakStacks),
		new BlockVar(SoloPlayerBlock, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>()
	];

	public override Task BeforeAttack(AttackCommand command)
	{
		if (_interceptedCommand == null
			&& command != null
			&& command.Attacker == Owner
			&& Owner is { IsEnemy: true, IsAlive: true }
			&& command.TargetSide == CombatSide.Player
			&& command.DamageProps.IsPoweredAttack())
		{
			_interceptedCommand = command;
			_capturedPrimaryTarget = null;
			_capturedDamage = 0m;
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
		if (dealer != Owner
			|| Owner == null
			|| !Owner.IsEnemy
			|| target == null
			|| !target.IsPlayer
			|| !props.IsPoweredAttack())
		{
			return 1m;
		}

		if (_interceptedCommand != null)
		{
			_capturedPrimaryTarget ??= target;
			if (target == _capturedPrimaryTarget && amount > 0m)
			{
				_capturedDamage += amount;
			}
		}

		return 0m;
	}

	public override async Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_interceptedCommand == null || command != _interceptedCommand)
		{
			return;
		}

		_interceptedCommand = null;
		_capturedPrimaryTarget = null;
		decimal capturedDamage = _capturedDamage;
		_capturedDamage = 0m;

		if (Owner == null || !Owner.IsAlive || CombatState == null)
		{
			return;
		}

		Flash();

		List<Creature> allies = CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && enemy != Owner)
			.ToList();

		if (allies.Count > 0)
		{
			Creature allyTarget = CombatState.RunState.Rng.CombatTargets.NextItem(allies);
			decimal redirectDmg = Math.Clamp(capturedDamage > 0m ? Math.Floor(capturedDamage) : 10m, 1m, MaxRedirectDamage);
			await CreatureCmd.Damage(choiceContext, allyTarget, redirectDmg, ValueProp.Unpowered | ValueProp.Unblockable, Owner);
		}
		else
		{
			await CreatureCmd.Damage(choiceContext, Owner, SoloRecoilDamage, ValueProp.Unpowered | ValueProp.Unblockable, Owner);
			if (Owner.IsAlive)
			{
				await PowerCmd.Apply<WeakPower>(choiceContext, Owner, SoloWeakStacks, Applier, null);
			}

			Creature? beneficiary = ResolveBeneficiaryPlayerCreature();
			if (beneficiary != null && beneficiary.IsAlive)
			{
				await CreatureCmd.GainBlock(beneficiary, SoloPlayerBlock, ValueProp.Unpowered, null);
			}
		}

		await NotifyVenusOwnersAsync();

		if (Owner != null && Owner.IsAlive && Owner.Powers.Contains(this))
		{
			await PowerCmd.Decrement(this);
		}
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy)
		{
			_interceptedCommand = null;
			_capturedPrimaryTarget = null;
			_capturedDamage = 0m;
		}

		return Task.CompletedTask;
	}

	private Creature? ResolveBeneficiaryPlayerCreature()
	{
		if (Applier is { IsPlayer: true, IsAlive: true })
		{
			return Applier;
		}

		return CombatState?.Players
			.FirstOrDefault(player => player.Creature.IsAlive && player.Relics.Any(relic => relic is Venus))
			?.Creature;
	}

	private async Task NotifyVenusOwnersAsync()
	{
		if (Applier?.Player != null)
		{
			Venus? venus = Applier.Player.Relics.OfType<Venus>().FirstOrDefault();
			if (venus != null)
			{
				await venus.NotifyCharmTriggeredAsync();
				return;
			}
		}

		if (CombatState == null)
		{
			return;
		}

		foreach (Player player in CombatState.Players)
		{
			Venus? venus = player.Relics.OfType<Venus>().FirstOrDefault();
			if (venus != null)
			{
				await venus.NotifyCharmTriggeredAsync();
			}
		}
	}
}
