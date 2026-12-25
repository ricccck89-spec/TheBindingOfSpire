using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilChest : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "LilChestFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_chest.png";
	public override int Damage => 0;
	public override int VictoryGold => 16;
}
