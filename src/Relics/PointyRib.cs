using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class PointyRib : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "POINTY_RIB.title";
	public override string EmbeddedTextureFile => "vfx_familiar_pointy_rib.png";
	public override int PetHp => 20;
	public override int ThornsAmount => 5;
}
