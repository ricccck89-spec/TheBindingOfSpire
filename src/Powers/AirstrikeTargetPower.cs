using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Doctor's Remote guided airstrike beacon.
/// Each player-side attack hit against this target during the turn adds +3 base missile damage (up to +18).
/// At the end of the player turn, the missile strikes for full bomb-modifier-scaled damage (50% splash to other enemies).
/// If the marked enemy dies early, the beacon automatically locks onto the lowest-HP living enemy.
/// </summary>
public class AirstrikeTargetPower : PowerModel
{
	public const int DefaultBaseDamage = 18;
	public const int HitBonusAmount = 3;
	public const int MaxBonusAmount = 18;

	private bool _detonated;

	public Player? SourcePlayer { get; set; }

	public int BaseDamage { get; set; } = DefaultBaseDamage;

	public int BonusDamage { get; set; }

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("HitBonus", HitBonusAmount),
		new IntVar("MaxBonus", MaxBonusAmount),
		new IntVar("CurrentBonus", 0m)
	];

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		if (applier?.Player != null && SourcePlayer == null)
		{
			SourcePlayer = applier.Player;
		}
		SyncBonusVar();
		return Task.CompletedTask;
	}

	private void SyncBonusVar()
	{
		if (DynamicVars.ContainsKey("CurrentBonus"))
		{
			DynamicVars["CurrentBonus"].BaseValue = BonusDamage;
		}
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult damageResult,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (_detonated
			|| target != Owner
			|| Owner == null
			|| !Owner.IsAlive
			|| BonusDamage >= MaxBonusAmount
			|| dealer == null
			|| dealer.Side != CombatSide.Player)
		{
			return;
		}

		bool isAttackHit = cardSource?.Type == CardType.Attack || !props.HasFlag(ValueProp.Unpowered);
		if (!isAttackHit || (damageResult.TotalDamage <= 0 && damageResult.BlockedDamage <= 0))
		{
			return;
		}

		int delta = Math.Min(HitBonusAmount, MaxBonusAmount - BonusDamage);
		if (delta <= 0)
		{
			return;
		}

		BonusDamage += delta;
		SyncBonusVar();
		Flash();
		await PowerCmd.ModifyAmount(choiceContext, this, delta, dealer, null, silent: true);
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? source,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (_detonated || creature != Owner || wasRemovalPrevented)
		{
			return;
		}

		_detonated = true;
		ICombatState? combatState = CombatState ?? creature.CombatState;
		if (combatState == null)
		{
			return;
		}

		Creature? nextEnemy = combatState.HittableEnemies
			.Where(e => e.IsAlive && e != creature)
			.OrderBy(e => e.CurrentHp)
			.ThenBy(e => e.Name)
			.FirstOrDefault();
		if (nextEnemy == null)
		{
			return;
		}

		int totalBase = Math.Max(BaseDamage + BonusDamage, Amount);
		AirstrikeTargetPower transferred = (AirstrikeTargetPower)ModelDb.Power<AirstrikeTargetPower>().ToMutable();
		transferred.SourcePlayer = SourcePlayer;
		transferred.BaseDamage = BaseDamage;
		transferred.BonusDamage = BonusDamage;
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DRSREMOTE_WARNING, 0.58f);
		await PowerCmd.Apply(choiceContext, transferred, nextEnemy, totalBase, SourcePlayer?.Creature, null);
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (_detonated || side != CombatSide.Player || Owner == null)
		{
			return;
		}

		_detonated = true;
		ICombatState? combatState = CombatState ?? Owner.CombatState;
		List<Creature> aliveEnemies = combatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? [];

		Creature? primaryTarget = Owner.IsAlive
			? Owner
			: aliveEnemies.OrderBy(e => e.CurrentHp).ThenBy(e => e.Name).FirstOrDefault();

		if (primaryTarget == null || aliveEnemies.Count == 0)
		{
			if (Owner.IsAlive && Owner.Powers.Contains(this))
			{
				await PowerCmd.Remove(this);
			}
			return;
		}

		Player? player = SourcePlayer ?? combatState?.Players.FirstOrDefault(p => p.Creature.IsAlive);
		Flash();
		await RelicPresentationHelper.PlayDoctorsRemoteStrikeAsync(primaryTarget);

		BombVisualHelper.BombModifiers mods = BombCmd.ResolveEffectiveModifiers(player);
		decimal rawDamage = Math.Max(BaseDamage + BonusDamage, Amount);
		decimal mainDamage = BombCmd.ComputeBlastDamage(rawDamage, mods, isCardSource: false);
		decimal splashDamage = Math.Round(mainDamage * 0.5m);

		if (primaryTarget.IsAlive)
		{
			await CreatureCmd.Damage(choiceContext, primaryTarget, mainDamage, ValueProp.Unpowered, player?.Creature);
		}

		foreach (Creature other in aliveEnemies)
		{
			if (other != primaryTarget && other.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, other, splashDamage, ValueProp.Unpowered, player?.Creature);
			}
		}

		if (player != null)
		{
			await BombCmd.ApplyBombModifiersAfterBlastAsync(player, choiceContext, aliveEnemies, mods, isCardSource: false);
		}

		if (Owner.IsAlive && Owner.Powers.Contains(this))
		{
			await PowerCmd.Remove(this);
		}
	}
}
