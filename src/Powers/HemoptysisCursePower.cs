using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Hemoptysis curse debuff: the host takes +3 flat tearing damage per stack from Attacks,
/// Brimstone, and player piercing damage. On death, erupts in a blood burst dealing 20% Max HP
/// (clamped 10-35) to other enemies and spreading 1 stack of curse.
/// </summary>
public class HemoptysisCursePower : PowerModel
{
	public const decimal BonusDamagePerStack = 3m;
	public const int BurstPercent = 20;
	public const int MinBurstDamage = 10;
	public const int MaxBurstDamage = 35;

	private static int _bloodBurstDepth;

	public static bool IsResolvingBloodBurst => _bloodBurstDepth > 0;

	public override PowerType Type => PowerType.Debuff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("BonusPerStack", BonusDamagePerStack),
		new IntVar("BurstPercent", BurstPercent),
		new IntVar("MinBurst", MinBurstDamage),
		new IntVar("MaxBurst", MaxBurstDamage)
	];

	public override decimal ModifyDamageAdditive(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (target != Owner || amount <= 0m || Amount <= 0 || IsResolvingBloodBurst)
		{
			return 0m;
		}

		bool qualifies = props.IsPoweredAttack()
			|| cardSource is BrimstoneCard
			|| (props.HasFlag(ValueProp.Unblockable) && dealer is { IsPlayer: true });

		return qualifies ? Amount * BonusDamagePerStack : 0m;
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? source,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (creature != Owner || wasRemovalPrevented || IsResolvingBloodBurst || CombatState == null)
		{
			return;
		}

		Flash();
		IsaacAttackVfx.PlayHaemolacriaBurst(Owner);
		int burstIdx = Rng.Chaotic.NextInt(0, 2);
		TaskHelper.RunSafely(PlayBloodBurstSfxAsync($"res://BindingOfTheSpire/audio/sfx/death_burst_large_{burstIdx}.wav", 0.55f, 0.08f));

		List<Creature> others = CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && enemy != Owner)
			.ToList();
		if (others.Count == 0)
		{
			return;
		}

		int burstDamage = Math.Clamp((int)Math.Round(Owner.MaxHp * (BurstPercent / 100.0)), MinBurstDamage, MaxBurstDamage);

		_bloodBurstDepth++;
		try
		{
			await CreatureCmd.Damage(choiceContext, others, burstDamage, ValueProp.Unpowered, Applier ?? Owner);
			List<Creature> survivors = others.Where(enemy => enemy.IsAlive).ToList();
			if (survivors.Count > 0)
			{
				await PowerCmd.Apply<HemoptysisCursePower>(choiceContext, survivors, 1m, Applier, null);
			}
		}
		finally
		{
			_bloodBurstDepth--;
		}
	}

	private static async Task PlayBloodBurstSfxAsync(string clipPath, float volume, float delaySeconds)
	{
		await Cmd.Wait(delaySeconds);
		AudioPlaybackService.Instance?.PlaySound(clipPath, volume);
	}
}
