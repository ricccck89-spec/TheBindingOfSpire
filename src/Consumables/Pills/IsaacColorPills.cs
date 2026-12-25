using MegaCrit.Sts2.Core.Entities.Potions;

namespace BindingOfTheSpire.Consumables.Pills;

// =========================================================================
// 13 Standard Color Pills
// =========================================================================

public sealed class IsaacPillBlueBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlueBlue;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_blue_blue.png";
}

public sealed class IsaacPillWhiteBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteBlue;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_white_blue.png";
}

public sealed class IsaacPillOrangeOrange : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.OrangeOrange;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_orange_orange.png";
}

public sealed class IsaacPillWhiteWhite : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteWhite;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_white_white.png";
}

public sealed class IsaacPillRedDotsRed : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.RedDotsRed;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_reddots_red.png";
}

public sealed class IsaacPillPinkRed : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.PinkRed;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_pink_red.png";
}

public sealed class IsaacPillBlueCadetBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlueCadetBlue;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_blue_cadetblue.png";
}

public sealed class IsaacPillYellowOrange : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.YellowOrange;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_yellow_orange.png";
}

public sealed class IsaacPillOrangeDotsWhite : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.OrangeDotsWhite;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_orangedots_white.png";
}

public sealed class IsaacPillWhiteAzure : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteAzure;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_white_azure.png";
}

public sealed class IsaacPillBlackYellow : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlackYellow;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_black_yellow.png";
}

public sealed class IsaacPillWhiteBlack : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteBlack;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_white_black.png";
}

public sealed class IsaacPillWhiteYellow : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteYellow;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override int DropWeight => 6;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_white_yellow.png";
}

// =========================================================================
// 13 Horse Pill Color Variants
// =========================================================================

public sealed class IsaacHorsePillBlueBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlueBlue;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_blue_blue.png";
}

public sealed class IsaacHorsePillWhiteBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteBlue;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_white_blue.png";
}

public sealed class IsaacHorsePillOrangeOrange : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.OrangeOrange;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_orange_orange.png";
}

public sealed class IsaacHorsePillWhiteWhite : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteWhite;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_white_white.png";
}

public sealed class IsaacHorsePillRedDotsRed : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.RedDotsRed;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_reddots_red.png";
}

public sealed class IsaacHorsePillPinkRed : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.PinkRed;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_pink_red.png";
}

public sealed class IsaacHorsePillBlueCadetBlue : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlueCadetBlue;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_blue_cadetblue.png";
}

public sealed class IsaacHorsePillYellowOrange : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.YellowOrange;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_yellow_orange.png";
}

public sealed class IsaacHorsePillOrangeDotsWhite : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.OrangeDotsWhite;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_orangedots_white.png";
}

public sealed class IsaacHorsePillWhiteAzure : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteAzure;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_white_azure.png";
}

public sealed class IsaacHorsePillBlackYellow : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.BlackYellow;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_black_yellow.png";
}

public sealed class IsaacHorsePillWhiteBlack : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteBlack;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_white_black.png";
}

public sealed class IsaacHorsePillWhiteYellow : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.WhiteYellow;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override int DropWeight => 3;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_white_yellow.png";
}

// =========================================================================
// Gold Pill & Golden Horse Pill
// =========================================================================

public sealed class IsaacPillGold : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.Gold;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override int DropWeight => 2;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/pill_gold.png";
}

public sealed class IsaacHorsePillGold : IsaacPillConsumable
{
	public override PillColorId PillColor => PillColorId.Gold;
	public override bool IsHorsePill => true;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override int DropWeight => 1;
	public override string CustomIconPath => "res://BindingOfTheSpire/consumables/pills/horse_pill_gold.png";
}
