using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Swallowed Penny (Isaac Trinket #1): Whenever you take unblocked damage, gain Gold.
/// </summary>
public sealed class SwallowedPennyTrinket : TrinketEffectBase
{
	public const string TrinketId = "swallowed_penny";
	public const int GoldPerHit = 8;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_SWALLOWED_PENNY.title",
			descriptionLocKey: "ISAAC_TRINKET_SWALLOWED_PENNY.description",
			iconFileName: "trinket_swallowed_penny.png",
			rarity: TrinketRarity.Common,
			tags: new[] { TrinketTags.Economy, TrinketTags.Combat },
			effectFactory: () => new SwallowedPennyTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int gold = state?.IsGolden == true ? GoldPerHit * 2 : GoldPerHit;
		descLoc.Add("Gold", gold);
	}

	public override async Task OnPlayerDamaged(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource, TrinketRuntimeState state)
	{
		if (result.UnblockedDamage <= 0 || player.Creature.IsDead)
		{
			return;
		}
		int gold = state.IsGolden ? GoldPerHit * 2 : GoldPerHit;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await PlayerCmd.GainGold(gold, player);
	}
}
