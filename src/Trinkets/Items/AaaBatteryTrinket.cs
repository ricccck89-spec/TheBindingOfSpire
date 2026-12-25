using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// AAA Battery (Isaac Trinket #3): Grants bonus Energy on Turn 1 and extra charge for Isaac active relics after combat victory.
/// </summary>
public sealed class AaaBatteryTrinket : TrinketEffectBase
{
	public const string TrinketId = "aaa_battery";
	public const int TurnOneEnergy = 1;
	public const int ExtraCharge = 1;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_AAA_BATTERY.title",
			descriptionLocKey: "ISAAC_TRINKET_AAA_BATTERY.description",
			iconFileName: "trinket_aaa_battery.png",
			rarity: TrinketRarity.Uncommon,
			tags: new[] { TrinketTags.Combat, TrinketTags.Exploration },
			effectFactory: () => new AaaBatteryTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int energy = state?.IsGolden == true ? TurnOneEnergy * 2 : TurnOneEnergy;
		int charge = state?.IsGolden == true ? ExtraCharge * 2 : ExtraCharge;
		descLoc.Add("Energy", energy);
		descLoc.Add("Charge", charge);
	}

	public override async Task OnTurnStart(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state)
	{
		if (combatState.RoundNumber != 1)
		{
			return;
		}
		int energy = state.IsGolden ? TurnOneEnergy * 2 : TurnOneEnergy;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await PlayerCmd.GainEnergy(energy, player);
	}

	public override Task OnBattleVictory(Player player, CombatRoom room, TrinketRuntimeState state)
	{
		int charge = state.IsGolden ? ExtraCharge * 2 : ExtraCharge;
		bool anyCharged = false;
		foreach (RelicModel relic in player.Relics)
		{
			if (relic is IChargeableRelic chargeable)
			{
				int before = chargeable.CurrentCharge;
				chargeable.IncreaseCharge(charge);
				if (chargeable.CurrentCharge != before)
				{
					anyCharged = true;
				}
			}
		}
		if (anyCharged)
		{
			NTopBarTrinketPatch.FlashIfLocal(player);
		}
		return Task.CompletedTask;
	}
}
