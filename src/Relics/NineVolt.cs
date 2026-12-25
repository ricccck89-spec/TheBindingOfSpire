using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Hooks;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class NineVolt : RelicModel, IChargeSpentListener
{
	private static readonly string[] ZapSfxIds =
	[
		AudioClipIds.SFX_TECH_ZERO_ZAP_1,
		AudioClipIds.SFX_TECH_ZERO_ZAP_2
	];

	private int _arcsFiredThisTurn;
	private bool _highCostCardArcTriggeredThisTurn;

	public override RelicRarity Rarity => RelicRarity.Shop;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("RefundCharge", 1m),
		new IntVar("ArcDamage", 6m),
		new IntVar("ArcVulnerable", 1m),
		new IntVar("MaxArcsPerTurn", 2m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override Task AfterObtained()
	{
		bool filledAny = false;
		foreach (RelicModel relic in Owner.Relics)
		{
			if (relic is not IChargeableRelic chargeableRelic)
			{
				continue;
			}

			int maxCharge = (int)chargeableRelic.DynamicVars["Charge"].PreviewValue;
			if (chargeableRelic.CurrentCharge < maxCharge)
			{
				chargeableRelic.CurrentCharge = maxCharge;
				chargeableRelic.RefreshCounter();
				filledAny = true;
			}
		}

		if (filledAny)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.72f);
		}

		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		_arcsFiredThisTurn = 0;
		_highCostCardArcTriggeredThisTurn = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_arcsFiredThisTurn = 0;
		_highCostCardArcTriggeredThisTurn = false;
		return Task.CompletedTask;
	}

	public void OnAfterConsumeCharge(IChargeableRelic chargeableRelic, int charge)
	{
		if (chargeableRelic.Owner != Owner)
		{
			return;
		}

		// 需求 ≥2 充能的遗物使用后立即返还 1 充能
		if (chargeableRelic.DynamicVars["Charge"].BaseValue >= 2m)
		{
			chargeableRelic.IncreaseCharge(DynamicVars["RefundCharge"].IntValue);
		}

		// 战斗内发动充能遗物时迸发高压电弧（每回合最多 2 次）
		if (CombatManager.Instance.IsInProgress && _arcsFiredThisTurn < DynamicVars["MaxArcsPerTurn"].IntValue)
		{
			_arcsFiredThisTurn++;
			TaskHelper.RunSafely(FireArcAsync(new ThrowingPlayerChoiceContext()));
		}
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return Task.CompletedTask;
		}

		_arcsFiredThisTurn = 0;
		_highCostCardArcTriggeredThisTurn = false;

		// 1 充能遗物在第 2 / 4 / 6 回合开始时自动 +1 充能
		int roundNumber = Owner.Creature.CombatState?.RoundNumber ?? 0;
		if (roundNumber is not (2 or 4 or 6))
		{
			return Task.CompletedTask;
		}

		bool rechargedAny = false;
		foreach (RelicModel relic in player.Relics)
		{
			if (relic is not IChargeableRelic chargeableRelic || chargeableRelic.DynamicVars["Charge"].BaseValue != 1m)
			{
				continue;
			}

			int previousCharge = chargeableRelic.CurrentCharge;
			chargeableRelic.IncreaseCharge(1);
			if (chargeableRelic.CurrentCharge > previousCharge)
			{
				rechargedAny = true;
			}
		}

		if (rechargedAny)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.65f);
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress
			|| cardPlay?.Card?.Owner != Owner
			|| _highCostCardArcTriggeredThisTurn
			|| _arcsFiredThisTurn >= DynamicVars["MaxArcsPerTurn"].IntValue)
		{
			return;
		}

		bool isHighCost = cardPlay.Resources.EnergySpent >= 2
			|| (!cardPlay.Card.EnergyCost.CostsX && cardPlay.Card.EnergyCost.GetResolved() >= 2);
		if (!isHighCost)
		{
			return;
		}

		_highCostCardArcTriggeredThisTurn = true;
		_arcsFiredThisTurn++;
		await FireArcAsync(context);
	}

	private async Task FireArcAsync(PlayerChoiceContext choiceContext)
	{
		ICombatState? combatState = Owner?.Creature?.CombatState;
		if (combatState == null || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		List<Creature> aliveEnemies = combatState.HittableEnemies
			.Where(enemy => enemy.IsAlive)
			.ToList();
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		Creature target = aliveEnemies[Owner.RunState.Rng.CombatTargets.NextInt(aliveEnemies.Count)];
		Flash([target]);
		RelicPresentationHelper.PlayEmbeddedSfxVariant(ZapSfxIds, 0.62f);

		await CreatureCmd.Damage(
			choiceContext,
			target,
			DynamicVars["ArcDamage"].BaseValue,
			ValueProp.Unpowered,
			Owner.Creature,
			null,
			null);

		if (target.IsAlive)
		{
			await PowerCmd.Apply<VulnerablePower>(
				choiceContext,
				target,
				DynamicVars["ArcVulnerable"].BaseValue,
				Owner.Creature,
				null);
		}
	}
}
