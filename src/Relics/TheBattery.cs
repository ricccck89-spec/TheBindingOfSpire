using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Hooks;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class TheBattery : RelicModel, IChargeSpentListener
{
	private bool _usedChargeableRelicThisCombat;

	public override RelicRarity Rarity => RelicRarity.Shop;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("EliteBossBonusCharge", 2m),
		new IntVar("NormalUnusedBonusCharge", 1m),
		new IntVar("OverchargeEnergy", 1m),
		new IntVar("OverchargeDraw", 1m),
		new IntVar("FallbackEnergy", 1m)
	];

	public override Task BeforeCombatStart()
	{
		_usedChargeableRelicThisCombat = false;
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_usedChargeableRelicThisCombat = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		// 若尚未持有任何充能遗物，每场战斗第 1 回合获得 +1 能量兜底
		if ((Owner.Creature.CombatState?.RoundNumber ?? 0) == 1 && !Owner.Relics.Any(relic => relic is IChargeableRelic))
		{
			Flash();
			await PlayerCmd.GainEnergy(DynamicVars["FallbackEnergy"].BaseValue, Owner);
		}
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		int bonusCharge = 0;
		if (room.RoomType is RoomType.Elite or RoomType.Boss)
		{
			bonusCharge = DynamicVars["EliteBossBonusCharge"].IntValue;
		}
		else if (room.RoomType == RoomType.Monster && !_usedChargeableRelicThisCombat)
		{
			bonusCharge = DynamicVars["NormalUnusedBonusCharge"].IntValue;
		}

		if (bonusCharge <= 0)
		{
			return Task.CompletedTask;
		}

		bool rechargedAny = false;
		foreach (RelicModel relic in Owner.Relics)
		{
			if (relic is not IChargeableRelic chargeableRelic)
			{
				continue;
			}

			int before = chargeableRelic.CurrentCharge;
			chargeableRelic.IncreaseCharge(bonusCharge);
			if (chargeableRelic.CurrentCharge > before)
			{
				rechargedAny = true;
			}
		}

		if (rechargedAny)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BATTERY_CHARGE, 0.68f);
		}

		return Task.CompletedTask;
	}

	public void OnAfterConsumeCharge(IChargeableRelic chargeableRelic, int charge)
	{
		if (chargeableRelic.Owner != Owner)
		{
			return;
		}

		if (CombatManager.Instance.IsInProgress)
		{
			_usedChargeableRelicThisCombat = true;
		}

		// 判定本次消耗前是否处于过充区间（扣完充能后仍有余量 > 0）。
		// 若 NineVolt 在遗物栏排在 TheBattery 之前且本次消耗 ≥2 充能，NineVolt 已先返还了 1 充能，此处予以扣除避免误判。
		int nineVoltOffset = GetPriorNineVoltRefundOffset(charge);
		bool wasOvercharged = chargeableRelic.CurrentCharge - nineVoltOffset > 0;
		if (!wasOvercharged || !CombatManager.Instance.IsInProgress)
		{
			return;
		}

		TaskHelper.RunSafely(GrantOverchargeRewardAsync());
	}

	private int GetPriorNineVoltRefundOffset(int chargeCost)
	{
		if (chargeCost < 2 || Owner == null)
		{
			return 0;
		}

		for (int i = 0; i < Owner.Relics.Count; i++)
		{
			RelicModel relic = Owner.Relics[i];
			if (ReferenceEquals(relic, this))
			{
				return 0;
			}
			if (relic is NineVolt)
			{
				return 1;
			}
		}

		return 0;
	}

	private async Task GrantOverchargeRewardAsync()
	{
		if (!CombatManager.Instance.IsInProgress || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TECH_ZERO_ZAP_1, 0.58f);
		var choiceContext = new ThrowingPlayerChoiceContext();
		await PlayerCmd.GainEnergy(DynamicVars["OverchargeEnergy"].BaseValue, Owner);
		await CardPileCmd.Draw(choiceContext, DynamicVars["OverchargeDraw"].BaseValue, Owner);
	}
}
