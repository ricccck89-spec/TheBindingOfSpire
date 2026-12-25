using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Hemoptysis : RelicModel
{
	private const int AttackInterval = 4;
	private const decimal CurseStacks = 2m;
	private const decimal VulnerableStacks = 1m;

	private bool _inCombat;
	private int _attacksUntilSneeze;
	private CardModel? _pendingSneezeCard;
	private readonly HashSet<Creature> _sneezeTargets = [];

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => _inCombat;

	public override int DisplayAmount => _attacksUntilSneeze;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("AttackInterval", AttackInterval),
		new PowerVar<HemoptysisCursePower>(CurseStacks),
		new PowerVar<VulnerablePower>(VulnerableStacks),
		new IntVar("BonusPerStack", HemoptysisCursePower.BonusDamagePerStack),
		new IntVar("BurstPercent", HemoptysisCursePower.BurstPercent),
		new IntVar("MinBurst", HemoptysisCursePower.MinBurstDamage),
		new IntVar("MaxBurst", HemoptysisCursePower.MaxBurstDamage)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<HemoptysisCursePower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override Task BeforeCombatStart()
	{
		_inCombat = true;
		_attacksUntilSneeze = 0;
		_pendingSneezeCard = null;
		_sneezeTargets.Clear();
		Status = RelicStatus.Active;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return Task.CompletedTask;
		}

		if (_attacksUntilSneeze <= 0)
		{
			_pendingSneezeCard = cardPlay.Card;
			_sneezeTargets.Clear();
		}

		return Task.CompletedTask;
	}

	public override Task AfterAttack(PlayerChoiceContext choiceContext, AttackCommand command)
	{
		if (_pendingSneezeCard == null
			|| command?.Attacker != Owner?.Creature
			|| command.ModelSource != _pendingSneezeCard
			|| command.Results == null)
		{
			return Task.CompletedTask;
		}

		foreach (IEnumerable<DamageResult> wave in command.Results)
		{
			if (wave == null)
			{
				continue;
			}

			foreach (DamageResult result in wave)
			{
				if (result.Receiver != null && result.Receiver.IsEnemy)
				{
					_sneezeTargets.Add(result.Receiver);
				}
			}
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		if (_pendingSneezeCard != null && cardPlay.Card == _pendingSneezeCard)
		{
			_pendingSneezeCard = null;
			List<Creature> aliveTargets = _sneezeTargets.Where(target => target.IsAlive).ToList();
			_sneezeTargets.Clear();

			_attacksUntilSneeze = AttackInterval - 1;
			Status = RelicStatus.Normal;
			InvokeDisplayAmountChanged();

			if (aliveTargets.Count > 0)
			{
				Flash(aliveTargets);
				int variant = Rng.Chaotic.NextInt(1, 5);
				AudioPlaybackService.Instance?.PlaySound($"res://BindingOfTheSpire/audio/sfx/baby_brim_{variant}.wav", 0.55f);
				foreach (Creature target in aliveTargets)
				{
					IsaacAttackVfx.PlayBloodSplash(target);
				}

				await PowerCmd.Apply<HemoptysisCursePower>(context, aliveTargets, CurseStacks, Owner.Creature, null);
				await PowerCmd.Apply<VulnerablePower>(context, aliveTargets, VulnerableStacks, Owner.Creature, null);
			}

			return;
		}

		if (_attacksUntilSneeze > 0)
		{
			_attacksUntilSneeze--;
			Status = _attacksUntilSneeze == 0 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_inCombat = false;
		_attacksUntilSneeze = 0;
		_pendingSneezeCard = null;
		_sneezeTargets.Clear();
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
