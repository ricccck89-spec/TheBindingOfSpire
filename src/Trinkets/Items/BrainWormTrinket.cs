using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Brain Worm (Isaac Trinket #144): Homing precision — at the start of Turn 1, applies Vulnerable to all enemies.
/// </summary>
public sealed class BrainWormTrinket : TrinketEffectBase
{
	public const string TrinketId = "brain_worm";
	public const int VulnerableAmount = 2;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_BRAIN_WORM.title",
			descriptionLocKey: "ISAAC_TRINKET_BRAIN_WORM.description",
			iconFileName: "trinket_brain_worm.png",
			rarity: TrinketRarity.Uncommon,
			tags: new[] { TrinketTags.Offense, TrinketTags.Combat },
			effectFactory: () => new BrainWormTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int amount = state?.IsGolden == true ? VulnerableAmount * 2 : VulnerableAmount;
		descLoc.Add("Vulnerable", amount);
	}

	public override async Task OnTurnStart(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state)
	{
		if (combatState.RoundNumber != 1)
		{
			return;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e != null && e.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}
		int amount = state.IsGolden ? VulnerableAmount * 2 : VulnerableAmount;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await PowerCmd.Apply<VulnerablePower>(choiceContext, enemies, amount, player.Creature, null);
	}
}
