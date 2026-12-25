using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class GuppysHairball : RelicModel
{
	public const int MaxStacks = 12;

	private int _strengthGained;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 150;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.Static(StaticHoverTip.Block)
	];

	public override bool ShowCounter => true;

	public override int DisplayAmount => Stacks;

	public int Stacks => Math.Clamp(_strengthGained, 0, MaxStacks);

	public int Tier => Stacks >= 8 ? 3 : Stacks >= 4 ? 2 : 1;

	public int BlockPerTurn => Tier switch
	{
		3 => 9,
		2 => 7,
		_ => 5
	};

	public int HitDamage => 5 + 2 * Stacks;

	[SavedProperty]
	public int StrGained
	{
		get => _strengthGained;
		set
		{
			AssertMutable();
			Log.Info($"Saved GuppysHairball stacks: {value}");
			_strengthGained = Math.Clamp(value, 0, MaxStacks);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task BeforeCombatStart()
	{
		Creature pet = await PlayerCmd.AddPet<Pets.GuppysHairball>(Owner);
		if (pet.Monster is Pets.GuppysHairball hairball)
		{
			hairball.relic = this;
		}
		await pet.Monster.AfterAddedToRoom();
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != Owner.Creature.Side || !HasAliveHairballPet())
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, BlockPerTurn, ValueProp.Unpowered, null);
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented
			|| target == null
			|| target.Side == Owner.Creature.Side
			|| cardSource == null
			|| cardSource.Owner != Owner
			|| cardSource.Type != CardType.Attack
			|| !HasAliveHairballPet())
		{
			return;
		}

		bool shouldTriggerFatal = target.Powers.All(power => power.ShouldOwnerDeathTriggerFatal());
		if (!shouldTriggerFatal || Stacks >= MaxStacks)
		{
			return;
		}

		Flash();
		await AddStacksAsync(1);
	}

	public async Task AddStacksAsync(int delta)
	{
		if (delta <= 0 || Stacks >= MaxStacks)
		{
			return;
		}

		_strengthGained = Math.Clamp(_strengthGained + delta, 0, MaxStacks);
		InvokeDisplayAmountChanged();
		await RefreshActiveHairballAsync();
	}

	public void refreshCounter()
	{
		InvokeDisplayAmountChanged();
	}

	private bool HasAliveHairballPet() =>
		Owner?.Creature?.Pets.Any(pet => pet is { IsAlive: true, Monster: Pets.GuppysHairball }) == true;

	private async Task RefreshActiveHairballAsync()
	{
		if (Owner?.Creature == null)
		{
			return;
		}

		foreach (Creature pet in Owner.Creature.Pets)
		{
			if (pet is { IsAlive: true, Monster: Pets.GuppysHairball hairball })
			{
				await hairball.RefreshTierVisualAndIntentAsync();
			}
		}
	}
}
