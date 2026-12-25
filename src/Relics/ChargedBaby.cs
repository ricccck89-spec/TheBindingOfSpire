using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class ChargedBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "ChargedBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_charged_baby.png";
	public override int Damage => 0;
	public override int CombatStartCharge => 1;
}
