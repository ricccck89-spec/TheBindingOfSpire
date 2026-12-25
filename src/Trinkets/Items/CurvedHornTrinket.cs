using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Curved Horn (Isaac Trinket #35): Flat attack damage increase.
/// </summary>
public sealed class CurvedHornTrinket : TrinketEffectBase
{
	public const string TrinketId = "curved_horn";
	public const int BonusDamage = 2;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_CURVED_HORN.title",
			descriptionLocKey: "ISAAC_TRINKET_CURVED_HORN.description",
			iconFileName: "trinket_curved_horn.png",
			rarity: TrinketRarity.Uncommon,
			tags: new[] { TrinketTags.Offense, TrinketTags.Combat },
			effectFactory: () => new CurvedHornTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int bonus = state?.IsGolden == true ? BonusDamage * 2 : BonusDamage;
		descLoc.Add("Damage", bonus);
	}

	public override decimal ModifyDamageAdditive(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state)
	{
		if (dealer != player.Creature || !props.HasFlag(ValueProp.Move))
		{
			return 0m;
		}
		return state.IsGolden ? BonusDamage * 2 : BonusDamage;
	}
}
