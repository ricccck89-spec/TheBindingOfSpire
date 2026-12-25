using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Sticky fungal spore from Mucormycosis: applies 3 Poison on attachment and ticks down from 3.
/// Taking damage from the player's Attack card ripens it early (-1 turn per Attack card).
/// On reaching 0, explodes for 8 piercing damage, splashes 3 Poison to up to 2 enemies,
/// and spreads a secondary spore to 1 enemy.
/// </summary>
public class MucormycosisPower : PowerModel
{
	public const int DefaultCountdown = 3;
	public const decimal InitialPoison = 3m;
	public const decimal BurstDamage = 8m;
	public const decimal SplashPoison = 3m;
	public const int SplashTargetCount = 2;

	private bool _hasExploded;
	private bool _ripenedThisCardPlay;

	public bool IsSecondarySpore { get; set; }

	private bool CanSpread => !IsSecondarySpore && (Applier == null || Applier.IsPlayer);

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override PowerInstanceType InstanceType => PowerInstanceType.Instanced;

	public override bool ShouldScaleInMultiplayer => false;

	protected override string SmartDescriptionLocKey =>
		CanSpread ? base.SmartDescriptionLocKey : $"{Id.Entry}.secondarySmartDescription";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<PoisonPower>(InitialPoison),
		new DamageVar(BurstDamage, ValueProp.Unpowered | ValueProp.Unblockable)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<PoisonPower>()
	];

	public override async Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		_hasExploded = false;
		_ripenedThisCardPlay = false;
		if (applier is { IsPlayer: false })
		{
			IsSecondarySpore = true;
		}

		if (Owner != null && Owner.IsAlive)
		{
			await PowerCmd.Apply<PoisonPower>(new ThrowingPlayerChoiceContext(), Owner, InitialPoison, Applier ?? Owner, null);
		}
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Type == CardType.Attack)
		{
			_ripenedThisCardPlay = false;
		}

		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (_hasExploded
			|| _ripenedThisCardPlay
			|| target != Owner
			|| Owner == null
			|| !Owner.IsAlive
			|| result.TotalDamage <= 0
			|| dealer is not { IsPlayer: true }
			|| cardSource?.Type != CardType.Attack)
		{
			return;
		}

		_ripenedThisCardPlay = true;
		if (Amount > 1)
		{
			Flash();
			await PowerCmd.Decrement(this);
		}
		else
		{
			await ExplodeAsync(choiceContext);
		}
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		_ripenedThisCardPlay = false;
		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (_hasExploded || Owner == null || side != Owner.Side || Owner.IsDead)
		{
			return;
		}

		if (Amount > 1)
		{
			await PowerCmd.Decrement(this);
			return;
		}

		await ExplodeAsync(choiceContext);
	}

	private async Task ExplodeAsync(PlayerChoiceContext choiceContext)
	{
		if (_hasExploded || Owner == null)
		{
			return;
		}

		_hasExploded = true;
		Creature host = Owner;
		ICombatState? combatState = CombatState;
		Creature? originalApplier = Applier;

		Flash();
		RelicPresentationHelper.PlayFartCloudVfx(host, new Color(0.50f, 0.90f, 0.35f, 0.85f), 1.9f);
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.62f);

		if (host.IsAlive)
		{
			await CreatureCmd.Damage(choiceContext, host, BurstDamage, ValueProp.Unpowered | ValueProp.Unblockable, originalApplier ?? host);
		}

		if (combatState != null)
		{
			Rng rng = combatState.RunState.Rng.CombatTargets;
			List<Creature> aliveEnemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();

			// Splash 3 Poison to up to 2 distinct living enemies (preferring other enemies first).
			List<Creature> splashPool = aliveEnemies.Where(e => e != host).ToList();
			List<Creature> chosenSplash = [];
			while (chosenSplash.Count < SplashTargetCount && splashPool.Count > 0)
			{
				int idx = rng.NextInt(0, splashPool.Count);
				chosenSplash.Add(splashPool[idx]);
				splashPool.RemoveAt(idx);
			}
			if (chosenSplash.Count < SplashTargetCount && host.IsAlive && !chosenSplash.Contains(host))
			{
				chosenSplash.Add(host);
			}
			if (chosenSplash.Count > 0)
			{
				await PowerCmd.Apply<PoisonPower>(choiceContext, chosenSplash, SplashPoison, originalApplier ?? host, null);
			}

			// Spread a secondary spore to 1 enemy.
			if (CanSpread)
			{
				List<Creature> spreadCandidates = combatState.HittableEnemies.Where(e => e.IsAlive && e != host).ToList();
				if (spreadCandidates.Count == 0 && host.IsAlive)
				{
					spreadCandidates.Add(host);
				}

				if (spreadCandidates.Count > 0)
				{
					Creature spreadTarget = rng.NextItem(spreadCandidates);
					MucormycosisPower secondarySpore = (MucormycosisPower)ModelDb.Power<MucormycosisPower>().ToMutable();
					secondarySpore.IsSecondarySpore = true;
					await PowerCmd.Apply(choiceContext, secondarySpore, spreadTarget, DefaultCountdown, host, null);
				}
			}
		}

		if (host.Powers.Contains(this))
		{
			await PowerCmd.Remove(this);
		}
	}
}
