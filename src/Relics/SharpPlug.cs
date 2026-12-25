using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Hooks;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class SharpPlug : RelicModel, IClickableRelic, IChargeSpentListener
{
	public const int HpCostPerCharge = 3;
	public const int MaxChargesPerUse = 2;
	public const int HighVoltageArcDamage = 8;

	private int _highVoltageArcCharges;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override bool ShowCounter => _highVoltageArcCharges > 0;

	public override int DisplayAmount => _highVoltageArcCharges;

	public bool Activated =>
		Owner?.Creature != null
		&& Owner.Creature.CurrentHp > HpCostPerCharge
		&& Owner.Relics.OfType<IChargeableRelic>().Any(NeedsCharge);

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new HpLossVar(HpCostPerCharge),
		new IntVar("MaxCharges", MaxChargesPerUse),
		new DamageVar(HighVoltageArcDamage, ValueProp.Unblockable | ValueProp.Unpowered),
		new EnergyVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.ForEnergy(this)
	];

	private static bool NeedsCharge(IChargeableRelic relic)
	{
		return relic.DynamicVars.ContainsKey("Charge")
			&& relic.CurrentCharge < (int)relic.DynamicVars["Charge"].PreviewValue;
	}

	public override Task BeforeCombatStart()
	{
		_highVoltageArcCharges = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player && _highVoltageArcCharges > 0)
		{
			_highVoltageArcCharges = 0;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_highVoltageArcCharges = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public void OnAfterConsumeCharge(IChargeableRelic chargeableRelic, int charge)
	{
		if (_highVoltageArcCharges <= 0
			|| !CombatManager.Instance.IsInProgress
			|| Owner?.Creature == null
			|| !Owner.Creature.IsAlive
			|| chargeableRelic.Owner != Owner)
		{
			return;
		}

		_highVoltageArcCharges--;
		InvokeDisplayAmountChanged();
		TaskHelper.RunSafely(DischargeHighVoltageArcAsync());
	}

	private async Task DischargeHighVoltageArcAsync()
	{
		if (!CombatManager.Instance.IsInProgress || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		List<Creature> enemies = Owner.Creature.CombatState?.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList() ?? [];
		if (enemies.Count == 0)
		{
			return;
		}

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TECH_ZERO_ZAP_1, 0.72f);

		PlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				IsaacAttackVfx.PlayElectricArc(Owner.Creature, enemy, redVariant: false);
				await CreatureCmd.Damage(
					ctx,
					enemy,
					HighVoltageArcDamage,
					ValueProp.Unblockable | ValueProp.Unpowered,
					Owner.Creature);
			}
		}

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		List<RelicModel> rechargeableRelics = Owner.Relics
			.Where(r => r is IChargeableRelic chargeable && NeedsCharge(chargeable))
			.ToList();
		if (rechargeableRelics.Count == 0)
		{
			return;
		}

		IChargeableRelic? chosen = null;
		bool isMultiplayer = Owner.RunState.Players.Count > 1;
		if (rechargeableRelics.Count == 1 || isMultiplayer)
		{
			chosen = (IChargeableRelic)rechargeableRelics[0];
		}
		else
		{
			await RelicPickerCommand.FromSimpleGrid(playerChoiceContext, rechargeableRelics, Owner, relic =>
			{
				chosen = relic as IChargeableRelic;
			});
		}

		if (chosen == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		int maxCharge = (int)chosen.DynamicVars["Charge"].PreviewValue;
		int missing = Math.Max(0, maxCharge - chosen.CurrentCharge);
		int affordable = Math.Max(0, (Owner.Creature.CurrentHp - 1) / HpCostPerCharge);
		int chargesToRestore = Math.Min(MaxChargesPerUse, Math.Min(missing, affordable));
		if (chargesToRestore <= 0)
		{
			return;
		}

		int hpCost = chargesToRestore * HpCostPerCharge;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SHARP_PLUG, 0.72f);

		await CreatureCmd.Damage(
			choiceContext: playerChoiceContext,
			target: Owner.Creature,
			amount: hpCost,
			props: ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
			dealer: Owner.Creature);

		chosen.IncreaseCharge(chargesToRestore);

		if (CombatManager.Instance.IsInProgress && Owner.Creature.IsAlive)
		{
			_highVoltageArcCharges++;
			InvokeDisplayAmountChanged();

			if (Owner.Creature.CurrentHp * 2 <= Owner.Creature.MaxHp)
			{
				await PlayerCmd.GainEnergy(1m, Owner);
			}
		}
	}
}
