using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Cards;

public class MomsKnifeCard : CardModel
{
	private const int BaseHits = 3;
	private const int MaxBladeCharge = 3;
	private const int ReturnChargeThreshold = 2;

	private int _bladeCharge;

	internal bool PendingReturnNextTurn { get; private set; }

	public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];

	public override string PortraitPath => "res://BindingOfTheSpire/cards/moms_knife.png";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new DamageVar(4m, ValueProp.Move),
		new RepeatVar(BaseHits),
		new IntVar("BladeCharge", 0m),
		new IntVar("MeleeDamage", 6m),
		new PowerVar<VulnerablePower>(2m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public MomsKnifeCard()
		: base(1, CardType.Attack, CardRarity.Ancient, TargetType.AnyEnemy)
	{
	}

	internal void ConsumePendingReturn()
	{
		PendingReturnNextTurn = false;
	}

	private void SyncChargeVars()
	{
		DynamicVars["BladeCharge"].BaseValue = _bladeCharge;
		DynamicVars.Repeat.BaseValue = BaseHits + _bladeCharge;
	}

	protected override async Task OnPlay(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		int chargeUsed = _bladeCharge;
		SyncChargeVars();

		try
		{
			int shotCount = MultiShotHelper.GetShotCount(Owner);
			if (await IsaacWeaponSynergyResolver.TryResolveSynergyAsync(
				Owner,
				this,
				cardPlay,
				choiceContext,
				IsaacWeaponTag.MomsKnife,
				cardPlay.Target,
				shotCount))
			{
				if (chargeUsed >= ReturnChargeThreshold)
				{
					PendingReturnNextTurn = true;
				}
				return;
			}

			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_MOMS_KNIFE, 0.72f);
			List<Creature> piercedTargets = MomsKnifeVfxHelper.ResolvePiercedTargets(Owner.Creature, cardPlay.Target);
			await MomsKnifeVfxHelper.PlayKnifeVolleyAsync(
				Owner.Creature,
				cardPlay.Target,
				piercedTargets,
				knifeCount: shotCount,
				onHitWindowAsync: () => ExecuteKnifeDamageAsync(choiceContext, cardPlay, piercedTargets, chargeUsed));

			if (chargeUsed >= ReturnChargeThreshold)
			{
				foreach (Creature target in piercedTargets.Where(t => t.IsAlive))
				{
					await PowerCmd.Apply<VulnerablePower>(
						choiceContext,
						target,
						DynamicVars["VulnerablePower"].BaseValue,
						Owner.Creature,
						this);
				}

				PendingReturnNextTurn = true;
			}
		}
		finally
		{
			_bladeCharge = 0;
			SyncChargeVars();
		}
	}

	private async Task ExecuteKnifeDamageAsync(
		PlayerChoiceContext choiceContext,
		CardPlay cardPlay,
		IReadOnlyList<Creature> piercedTargets,
		int chargeUsed)
	{
		int baseHits = BaseHits + chargeUsed;

		if (piercedTargets.Count <= 1)
		{
			Creature? singleTarget = piercedTargets.Count == 1 ? piercedTargets[0] : cardPlay.Target;
			if (singleTarget == null)
			{
				return;
			}

			await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
				.WithHitCount(baseHits)
				.WithNoAttackerAnim()
				.FromCard(this, cardPlay)
				.Targeting(singleTarget)
				.Execute(choiceContext);
			return;
		}

		Creature attacker = Owner.Creature;
		ICombatState? combatState = CombatState ?? attacker.CombatState;
		if (combatState == null || attacker.IsDead)
		{
			return;
		}

		bool wasAttacking = attacker.IsAttacking;
		attacker.IsAttacking = true;
		try
		{
			await using AttackContext context = await AttackCommand.CreateContextAsync(combatState, choiceContext, cardPlay);
			AttackCommand? attackCommand = AccessTools.Field(typeof(AttackContext), "_attackCommand")?.GetValue(context) as AttackCommand;
			decimal totalHits = attackCommand != null
				? Hook.ModifyAttackHitCount(combatState, attackCommand, baseHits)
				: baseHits * MultiShotHelper.GetShotCount(Owner);

			List<DamageResult> allResults = [];
			for (int hitIndex = 0; hitIndex < totalHits; hitIndex++)
			{
				if (attacker.IsDead || (CombatManager.Instance.IsOverOrEnding && combatState.IsLiveCombat()))
				{
					break;
				}

				List<Creature> aliveTargets = piercedTargets.Where(target => target.IsAlive).ToList();
				if (aliveTargets.Count == 0 && combatState.IsLiveCombat())
				{
					break;
				}

				IEnumerable<DamageResult> hitResults = await CreatureCmd.Damage(
					choiceContext,
					aliveTargets,
					DynamicVars.Damage.BaseValue,
					ValueProp.Move,
					attacker,
					this,
					cardPlay);
				List<DamageResult> materializedHits = hitResults.ToList();
				context.AddHit(materializedHits);
				allResults.AddRange(materializedHits);
			}

			CombatManager.Instance.History.CreatureAttacked(combatState, attacker, allResults);
		}
		finally
		{
			attacker.IsAttacking = wasAttacking;
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != Owner.Creature.Side || !Owner.PlayerCombatState.Hand.Cards.Contains(this))
		{
			return;
		}

		_bladeCharge = Math.Min(MaxBladeCharge, _bladeCharge + 1);
		SyncChargeVars();

		ICombatState? combatState = CombatState ?? Owner.Creature.CombatState;
		Creature? frontEnemy = combatState?.HittableEnemies.FirstOrDefault(enemy => enemy.IsAlive);
		if (frontEnemy != null)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_MOMS_KNIFE, 0.55f);
			VfxCmd.PlayOnCreatureCenter(frontEnemy, "vfx/vfx_attack_slash");
			await CreatureCmd.Damage(
				choiceContext,
				frontEnemy,
				DynamicVars["MeleeDamage"].BaseValue,
				ValueProp.Unpowered,
				Owner.Creature,
				this,
				null);
		}
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner || !PendingReturnNextTurn)
		{
			return;
		}

		PendingReturnNextTurn = false;
		if (Owner.PlayerCombatState.DiscardPile.Cards.Contains(this))
		{
			await CardPileCmd.Add(this, Owner.PlayerCombatState.Hand);
		}
	}

	protected override void OnUpgrade()
	{
		DynamicVars.Damage.UpgradeValueBy(1m);
	}
}
