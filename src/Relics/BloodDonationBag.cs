using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class BloodDonationBag : RelicModel, IClickableRelic
{
	private const int MaxUsesPerCombat = 3;
	private static readonly int[] HpCosts = [3, 5, 7];
	private static readonly int[] GoldRewards = [12, 18, 25];

	private int _usesThisCombat;

	public override RelicRarity Rarity => RelicRarity.Common;

	public TargetType TargetType => TargetType.Self;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public override bool ShowCounter => true;

	public override int DisplayAmount => MaxUsesPerCombat - _usesThisCombat;

	public bool Activated
	{
		get
		{
			if (!IsMutable || Owner?.Creature == null || !CombatManager.Instance.IsInProgress)
			{
				return false;
			}
			if (_usesThisCombat >= MaxUsesPerCombat)
			{
				return false;
			}
			return Owner.Creature.CurrentHp > HpCosts[_usesThisCombat];
		}
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxUses", MaxUsesPerCombat),
		new IntVar("Energy", 1m)
	];

	public override Task BeforeCombatStart()
	{
		_usesThisCombat = 0;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_usesThisCombat = 0;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !CombatManager.Instance.IsInProgress || _usesThisCombat >= MaxUsesPerCombat)
		{
			return;
		}

		int hpCost = HpCosts[_usesThisCombat];
		if (Owner.Creature.CurrentHp <= hpCost)
		{
			return;
		}

		int goldReward = GoldRewards[_usesThisCombat];
		_usesThisCombat++;
		if (_usesThisCombat >= MaxUsesPerCombat)
		{
			Status = RelicStatus.Disabled;
		}
		InvokeDisplayAmountChanged();

		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_IV_BAG, 0.72f);
		_ = CreatureCmd.TriggerAnim(Owner.Creature, "Cast", Owner.Character.CastAnimDelay);
		VfxCmd.PlayOnCreatureCenter(Owner.Creature, "vfx/vfx_bloody_impact");

		// ValueProp.Unblockable 在 SoulHeartDamageInterceptor 中会跳过格挡与魂心直接扣红心，
		// 同时完整触发所有自伤/受击钩子
		await CreatureCmd.Damage(
			playerChoiceContext,
			Owner.Creature,
			hpCost,
			ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move,
			Owner.Creature);

		if (Owner.Creature.IsAlive)
		{
			await PlayerCmd.GainGold(goldReward, Owner);
			await PlayerCmd.GainEnergy(DynamicVars["Energy"].BaseValue, Owner);
		}
	}
}
