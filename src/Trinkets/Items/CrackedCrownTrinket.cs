using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Cracked Crown (Isaac Trinket #92): Multiplies your attack damage by +15% (+30% if Golden).
/// </summary>
public sealed class CrackedCrownTrinket : TrinketEffectBase
{
	public const string TrinketId = "cracked_crown";
	public const int BonusPercent = 15;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_CRACKED_CROWN.title",
			descriptionLocKey: "ISAAC_TRINKET_CRACKED_CROWN.description",
			iconFileName: "trinket_cracked_crown.png",
			rarity: TrinketRarity.Rare,
			tags: new[] { TrinketTags.Offense, TrinketTags.Combat },
			effectFactory: () => new CrackedCrownTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int pct = state?.IsGolden == true ? BonusPercent * 2 : BonusPercent;
		descLoc.Add("Percent", pct);
	}

	public override decimal ModifyDamageMultiplicative(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state)
	{
		if (dealer != player.Creature || !props.HasFlag(ValueProp.Move))
		{
			return 1m;
		}
		decimal pct = state.IsGolden ? BonusPercent * 2 : BonusPercent;
		return 1m + pct / 100m;
	}
}
