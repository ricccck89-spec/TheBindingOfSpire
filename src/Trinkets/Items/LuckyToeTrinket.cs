using System;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Lucky Toe (Isaac Trinket #42): Grants bonus Luck and increases all Gold gained.
/// </summary>
public sealed class LuckyToeTrinket : TrinketEffectBase
{
	public const string TrinketId = "lucky_toe";
	public const int BonusLuck = 2;
	public const int GoldBonusPercent = 15;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_LUCKY_TOE.title",
			descriptionLocKey: "ISAAC_TRINKET_LUCKY_TOE.description",
			iconFileName: "trinket_lucky_toe.png",
			rarity: TrinketRarity.Uncommon,
			tags: new[] { TrinketTags.Luck, TrinketTags.Economy },
			effectFactory: () => new LuckyToeTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int luck = state?.IsGolden == true ? BonusLuck * 2 : BonusLuck;
		int pct = state?.IsGolden == true ? GoldBonusPercent * 2 : GoldBonusPercent;
		descLoc.Add("Luck", luck);
		descLoc.Add("Percent", pct);
	}

	public override int GetLuckBonus(Player player, TrinketRuntimeState state)
	{
		return state.IsGolden ? BonusLuck * 2 : BonusLuck;
	}

	public override decimal ModifyGoldGained(Player player, decimal amount, TrinketRuntimeState state)
	{
		if (amount <= 0m)
		{
			return amount;
		}
		decimal pct = state.IsGolden ? GoldBonusPercent * 2 : GoldBonusPercent;
		return Math.Ceiling(amount * (1m + pct / 100m));
	}
}
