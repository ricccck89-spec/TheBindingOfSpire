using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SackOfPennies : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "SackOfPenniesFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_sack_of_pennies.png";
	public override int Damage => 0;
	public override int VictoryGold => 15;
}
