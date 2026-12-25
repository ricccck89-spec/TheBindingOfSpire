using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Powers;

public enum ChampionVariant
{
	Red = 0,
	Gold = 1,
	Purple = 2
}

/// <summary>
/// Marks a Champion enemy spawned by Champion Belt (+30% Max HP, +2 Strength, Red/Gold/Purple aura).
/// Killing a Champion grants its corresponding bounty and increments Champion Belt's permanent counter.
/// </summary>
public class ChampionEnemyPower : PowerModel
{
	public const int GoldBountyAmount = 20;
	public const int RedHealBountyAmount = 6;
	public const int PurpleFallbackGold = 15;

	private static readonly Color RedTint = new Color(1.25f, 0.72f, 0.72f, 1f);
	private static readonly Color GoldTint = new Color(1.25f, 1.12f, 0.62f, 1f);
	private static readonly Color PurpleTint = new Color(1.12f, 0.74f, 1.28f, 1f);

	private bool _bountyGranted;

	public ChampionVariant Variant { get; set; } = ChampionVariant.Red;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Single;

	public override bool ShouldScaleInMultiplayer => false;

	protected override string SmartDescriptionLocKey => Variant switch
	{
		ChampionVariant.Gold => $"{Id.Entry}.goldSmartDescription",
		ChampionVariant.Purple => $"{Id.Entry}.purpleSmartDescription",
		_ => $"{Id.Entry}.redSmartDescription"
	};

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new GoldVar(GoldBountyAmount),
		new HealVar(RedHealBountyAmount)
	];

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		_bountyGranted = false;
		ApplyVariantVisual(Owner, Variant);
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		RestoreVisual(oldOwner);
		return Task.CompletedTask;
	}

	public override async Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature creature,
		CardModel? source,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (creature != Owner || wasRemovalPrevented || _bountyGranted || CombatState == null)
		{
			return;
		}

		_bountyGranted = true;
		Flash();

		List<Player> beltHolders = CombatState.Players
			.Where(player => player.Creature.IsAlive && player.Relics.Any(relic => relic is ChampionBelt))
			.ToList();

		if (beltHolders.Count == 0)
		{
			return;
		}

		foreach (Player player in beltHolders)
		{
			ChampionBelt? belt = player.Relics.OfType<ChampionBelt>().FirstOrDefault();
			belt?.RecordChampionSlain();

			switch (Variant)
			{
				case ChampionVariant.Gold:
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_COINS_FALLING, 0.65f);
					await PlayerCmd.GainGold(GoldBountyAmount, player);
					break;
				case ChampionVariant.Red:
					belt?.QueuePostCombatHeal(RedHealBountyAmount);
					break;
				case ChampionVariant.Purple:
					bool granted = await ConsumableHelpers.GrantRandomConsumableAsync(player);
					if (!granted)
					{
						await PlayerCmd.GainGold(PurpleFallbackGold, player);
					}
					break;
			}
		}
	}

	private static void ApplyVariantVisual(Creature? creature, ChampionVariant variant)
	{
		if (creature == null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node) && node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			node.Visuals.Modulate = variant switch
			{
				ChampionVariant.Gold => GoldTint,
				ChampionVariant.Purple => PurpleTint,
				_ => RedTint
			};
		}
	}

	private static void RestoreVisual(Creature? creature)
	{
		if (creature == null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node) && node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			node.Visuals.Modulate = Colors.White;
		}
	}
}
