using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Contagion : RelicModel
{
	private static readonly string[] ContagionWavs =
	[
		"contagion_1.wav",
		"contagion_2.wav"
	];

	private const int CloudDurationTurns = 2;
	private const decimal InitialCloudPoison = 6m;
	private const decimal InitialCloudWeak = 1m;
	private const decimal TickPoison = 4m;
	private const decimal TickCorrodeDamage = 4m;
	private const int MinSpreadPoison = 4;
	private const int BossPoisonThreshold = 15;
	private const decimal BossBurstPoison = 5m;
	private const decimal BossBurstDamage = 6m;

	private int _cloudTurns;
	private bool _isPoisonBursting;
	private readonly Dictionary<Creature, int> _lastKnownPoison = [];
	private readonly Dictionary<Creature, int> _cachedDeathPoison = [];
	private readonly Dictionary<Creature, int> _poisonBurstMilestones = [];

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override bool ShowCounter => _cloudTurns > 0;

	public override int DisplayAmount => _cloudTurns;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("CloudTurns", CloudDurationTurns),
		new PowerVar<PoisonPower>(InitialCloudPoison),
		new PowerVar<WeakPower>(InitialCloudWeak),
		new IntVar("TickPoison", TickPoison),
		new IntVar("TickDamage", TickCorrodeDamage),
		new IntVar("MinSpread", MinSpreadPoison),
		new IntVar("BossThreshold", BossPoisonThreshold),
		new IntVar("BossBurstPoison", BossBurstPoison),
		new IntVar("BossBurstDamage", BossBurstDamage)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<PoisonPower>(),
		HoverTipFactory.FromPower<WeakPower>()
	];

	public override Task BeforeCombatStart()
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	public override async Task AfterPowerAmountChanged(
		PlayerChoiceContext choiceContext,
		PowerModel power,
		decimal amount,
		Creature? applier,
		CardModel? cardSource)
	{
		if (power is not PoisonPower || power.Owner is not { IsEnemy: true } enemy)
		{
			return;
		}

		int currentPoison = Math.Max(0, power.Amount);
		_lastKnownPoison[enemy] = currentPoison;

		if (_isPoisonBursting
			|| amount <= 0m
			|| !enemy.IsAlive
			|| !CombatManager.Instance.IsInProgress
			|| enemy.CombatState == null)
		{
			return;
		}

		bool isSoloOrBoss = enemy.CombatState.HittableEnemies.Count(e => e.IsAlive) == 1
			|| Owner.RunState.CurrentRoom is CombatRoom { RoomType: RoomType.Boss };
		if (!isSoloOrBoss)
		{
			return;
		}

		int triggeredMilestones = _poisonBurstMilestones.GetValueOrDefault(enemy);
		int reachedMilestones = currentPoison / BossPoisonThreshold;
		if (reachedMilestones <= triggeredMilestones)
		{
			return;
		}

		int burstsToRun = reachedMilestones - triggeredMilestones;
		_poisonBurstMilestones[enemy] = reachedMilestones;

		_isPoisonBursting = true;
		try
		{
			for (int i = 0; i < burstsToRun && enemy.IsAlive; i++)
			{
				Flash([enemy]);
				RelicPresentationHelper.PlayFartCloudVfx(enemy, new Color(0.55f, 0.95f, 0.45f, 0.88f), 2.0f);
				TaskHelper.RunSafely(PlayContagionSoundWithDelayAsync(0.60f, 0.05f));
				await PowerCmd.Apply<PoisonPower>(choiceContext, enemy, BossBurstPoison, Owner.Creature, null);
				if (enemy.IsAlive)
				{
					await CreatureCmd.Damage(choiceContext, enemy, BossBurstDamage, ValueProp.Unpowered | ValueProp.Unblockable, Owner.Creature);
				}
			}

			if (enemy.IsAlive)
			{
				int updatedPoison = enemy.GetPowerAmount<PoisonPower>();
				_lastKnownPoison[enemy] = updatedPoison;
				_poisonBurstMilestones[enemy] = Math.Max(_poisonBurstMilestones[enemy], updatedPoison / BossPoisonThreshold);
			}
		}
		finally
		{
			_isPoisonBursting = false;
		}
	}

	public override Task BeforeDeath(Creature creature)
	{
		if (creature is { IsEnemy: true })
		{
			int poisonNow = creature.GetPowerAmount<PoisonPower>();
			int known = _lastKnownPoison.GetValueOrDefault(creature);
			_cachedDeathPoison[creature] = Math.Max(poisonNow, known);
		}

		return Task.CompletedTask;
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (!CombatManager.Instance.IsInProgress
			|| wasRemovalPrevented
			|| !target.IsEnemy
			|| target.CombatState == null)
		{
			return;
		}

		int deadPoison = Math.Max(
			target.GetPowerAmount<PoisonPower>(),
			Math.Max(_cachedDeathPoison.GetValueOrDefault(target), _lastKnownPoison.GetValueOrDefault(target)));

		List<Creature> aliveOthers = target.CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && enemy != target)
			.ToList();

		bool cloudAlreadyActive = _cloudTurns > 0;
		_cloudTurns = CloudDurationTurns;
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();

		Flash([target]);
		RelicPresentationHelper.PlayFartCloudVfx(target, new Color(0.55f, 0.95f, 0.45f, 0.92f), 2.5f);
		TaskHelper.RunSafely(PlayContagionSoundWithDelayAsync(0.65f, 0.08f));

		if (aliveOthers.Count == 0)
		{
			return;
		}

		if (!cloudAlreadyActive)
		{
			await PowerCmd.Apply<PoisonPower>(choiceContext, aliveOthers, InitialCloudPoison, Owner.Creature, null);
			await PowerCmd.Apply<WeakPower>(choiceContext, aliveOthers, InitialCloudWeak, Owner.Creature, null);
		}
		else
		{
			int spreadPoison = Math.Max(MinSpreadPoison, deadPoison / 2);
			await PowerCmd.Apply<PoisonPower>(choiceContext, aliveOthers, spreadPoison, Owner.Creature, null);
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Enemy || _cloudTurns <= 0 || Owner?.Creature?.CombatState == null)
		{
			return;
		}

		List<Creature> aliveEnemies = Owner.Creature.CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList();

		_cloudTurns--;
		Status = _cloudTurns > 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();

		if (aliveEnemies.Count == 0)
		{
			return;
		}

		Flash(aliveEnemies);
		foreach (Creature enemy in aliveEnemies)
		{
			RelicPresentationHelper.PlayFartCloudVfx(enemy, new Color(0.52f, 0.92f, 0.42f, 0.78f), 1.9f);
		}
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_POISON_HURT, 0.58f);

		await PowerCmd.Apply<PoisonPower>(choiceContext, aliveEnemies, TickPoison, Owner.Creature, null);
		List<Creature> stillAlive = aliveEnemies.Where(enemy => enemy.IsAlive).ToList();
		if (stillAlive.Count > 0)
		{
			await CreatureCmd.Damage(choiceContext, stillAlive, TickCorrodeDamage, ValueProp.Unpowered | ValueProp.Unblockable, Owner.Creature);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCombatState();
		return Task.CompletedTask;
	}

	private void ResetCombatState()
	{
		_cloudTurns = 0;
		_isPoisonBursting = false;
		_lastKnownPoison.Clear();
		_cachedDeathPoison.Clear();
		_poisonBurstMilestones.Clear();
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}

	private static async Task PlayContagionSoundWithDelayAsync(float volume, float delaySeconds)
	{
		if (delaySeconds > 0f)
		{
			await Task.Delay((int)(delaySeconds * 1000f));
		}

		RelicPresentationHelper.PlayEmbeddedSfxVariant(ContagionWavs, Math.Max(volume, 0.65f));
	}
}
