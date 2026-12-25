using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class AcidBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "AcidBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_acid_baby.png";
	public override int Damage => 0;
	public override int VictoryGold => 18;
	public override int VictoryHeal => 2;
}
