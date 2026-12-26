using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class YumHeart : IChargeableRelic, IClickableRelic
{
	private int _nextAttackBonusThisTurn;
	private int _selfDamageTakenThisCombat;
	private bool _selfDamageChargedThisCombat;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(4m),
		new HealVar(10m),
		new HealVar("Heal2", 6m),
		new IntVar("MaxOverflowBlock", 16m),
		new IntVar("NextAttackBonus", 6m),
		new IntVar("OutOfCombatMissingPct", 25m),
		new IntVar("SelfDmgThreshold", 10m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public YumHeart()
	{
		_currentCharge = 4;
	}

	public override Task BeforeCombatStart()
	{
		_nextAttackBonusThisTurn = 0;
		_selfDamageTakenThisCombat = 0;
		_selfDamageChargedThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_nextAttackBonusThisTurn = 0;
		_selfDamageTakenThisCombat = 0;
		_selfDamageChargedThisCombat = false;
		return base.AfterCombatEnd(room);
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player)
		{
			_nextAttackBonusThisTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (_nextAttackBonusThisTurn > 0
			&& dealer == Owner?.Creature
			&& cardSource is { Type: CardType.Attack }
			&& !props.HasFlag(ValueProp.Unpowered))
		{
			return _nextAttackBonusThisTurn;
		}

		return 0m;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_nextAttackBonusThisTurn > 0
			&& cardPlay?.Card?.Owner == Owner
			&& cardPlay.Card.Type == CardType.Attack)
		{
			_nextAttackBonusThisTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!CombatManager.Instance.IsInProgress
			|| _selfDamageChargedThisCombat
			|| target != Owner?.Creature
			|| result.UnblockedDamage <= 0)
		{
			return Task.CompletedTask;
		}

		// 仅统计非敌人造成的自伤（如献血袋、剃刀、自残牌等）
		bool isSelfDamage = dealer == null || dealer == Owner.Creature;
		if (!isSelfDamage)
		{
			return Task.CompletedTask;
		}

		_selfDamageTakenThisCombat += result.UnblockedDamage;
		if (_selfDamageTakenThisCombat >= DynamicVars["SelfDmgThreshold"].IntValue)
		{
			_selfDamageChargedThisCombat = true;
			int before = _currentCharge;
			IncreaseCharge(1);
			if (_currentCharge > before)
			{
				Flash();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.65f);
			}
		}

		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		ConsumeCharge();
		AudioPlaybackService.Instance?.PlaySound(AudioClipIds.VAMP, 0.5f);

		bool inCombat = CombatManager.Instance?.IsInProgress ?? false;
		int baseSelfHeal = DynamicVars.Heal.IntValue;
		int allyHealAmount = DynamicVars["Heal2"].IntValue;

		foreach (Player player in Owner.RunState.Players)
		{
			if (player == Owner)
			{
				int missingBefore = Math.Max(0, player.Creature.MaxHp - player.Creature.CurrentHp);
				int totalHeal = baseSelfHeal;
				if (!inCombat && missingBefore > 0)
				{
					int missingBonus = (int)Math.Floor(missingBefore * (DynamicVars["OutOfCombatMissingPct"].BaseValue / 100m));
					totalHeal += missingBonus;
				}

				int overflow = Math.Max(0, totalHeal - missingBefore);
				await CreatureCmd.Heal(player.Creature, totalHeal);

				if (inCombat)
				{
					int blockGain = Math.Min(DynamicVars["MaxOverflowBlock"].IntValue, overflow);
					if (blockGain > 0)
					{
						await CreatureCmd.GainBlock(player.Creature, blockGain, ValueProp.Unpowered, null);
					}
					_nextAttackBonusThisTurn += DynamicVars["NextAttackBonus"].IntValue;
				}
			}
			else
			{
				await CreatureCmd.Heal(player.Creature, allyHealAmount);
			}

			if (player.PlayerCombatState is not { } combatState)
			{
				continue;
			}

			foreach (Creature pet in combatState.Pets)
			{
				if (pet.IsAlive)
				{
					await CreatureCmd.Heal(pet, allyHealAmount);
				}
			}
		}
	}
}
