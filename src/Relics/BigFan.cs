using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BigFan : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "BIG_FAN.title";
	public override string EmbeddedTextureFile => "vfx_familiar_big_fan.png";
	public override int PetHp => 40;
	public override int ThornsAmount => 2;
}
