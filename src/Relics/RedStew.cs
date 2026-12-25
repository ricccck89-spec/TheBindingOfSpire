using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class RedStew : RelicModel
{
	private const int MaxHeat = 12;
	private const int RestSiteReheatTarget = 8;
	private const int RoomDecay = 2;
	private const int TurnDecay = 1;
	private const decimal WarmBellyHeal = 2m;

	private int _counter = MaxHeat;
	private int _appliedCombatStrength;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public override int DisplayAmount => _counter;

	public override bool ShowCounter => true;

	public override bool IsUsedUp => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(6m),
		new IntVar("InitialHeat", MaxHeat),
		new IntVar("ReheatTarget", RestSiteReheatTarget),
		new HealVar(WarmBellyHeal)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.Static(StaticHoverTip.Fatal)
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			_counter = Math.Clamp(value, 0, MaxHeat);
			UpdateVisualStatus();
		}
	}

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.72f);
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);
		UpdateVisualStatus();
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		if (room is RestSiteRoom)
		{
			if (_counter < RestSiteReheatTarget)
			{
				_counter = RestSiteReheatTarget;
				Flash();
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_GULP, 0.56f);
			}
		}
		else if (_counter > 0)
		{
			_counter = Math.Max(0, _counter - RoomDecay);
		}

		UpdateVisualStatus();
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		_appliedCombatStrength = 0;
		if (_counter <= 0)
		{
			return;
		}

		int strength = ComputeStrengthFromHeat(_counter);
		int block = _counter;
		_appliedCombatStrength = strength;

		Flash([Owner.Creature]);
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, strength, Owner.Creature, null);
		await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Unpowered, null);
	}

	public override async Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side != CombatSide.Enemy || _counter <= 0)
		{
			return;
		}

		_counter = Math.Max(0, _counter - TurnDecay);
		UpdateVisualStatus();
		await SyncCombatStrengthAsync(choiceContext);
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented
			|| !creature.IsEnemy
			|| !creature.Powers.All(power => power.ShouldOwnerDeathTriggerFatal()))
		{
			return;
		}

		if (_counter < MaxHeat)
		{
			_counter = Math.Min(MaxHeat, _counter + 1);
			Flash([Owner.Creature]);
			UpdateVisualStatus();
			await SyncCombatStrengthAsync(choiceContext);
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (_counter <= 0 && Owner?.Creature != null && Owner.Creature.IsAlive)
		{
			Flash([Owner.Creature]);
			await CreatureCmd.Heal(Owner.Creature, WarmBellyHeal);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_appliedCombatStrength = 0;
		return Task.CompletedTask;
	}

	private static int ComputeStrengthFromHeat(int heat)
	{
		return heat <= 0 ? 0 : (heat + 1) / 2;
	}

	private async Task SyncCombatStrengthAsync(PlayerChoiceContext choiceContext)
	{
		if (!CombatManager.Instance.IsInProgress || Owner?.Creature == null || !Owner.Creature.IsAlive)
		{
			return;
		}

		int targetStrength = ComputeStrengthFromHeat(_counter);
		int delta = targetStrength - _appliedCombatStrength;
		if (delta != 0)
		{
			_appliedCombatStrength = targetStrength;
			await PowerCmd.Apply<StrengthPower>(choiceContext, Owner.Creature, delta, Owner.Creature, null);
		}
	}

	private void UpdateVisualStatus()
	{
		Status = _counter > 0 ? RelicStatus.Active : RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}
}
