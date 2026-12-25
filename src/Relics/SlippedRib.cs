using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SlippedRib : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "SLIPPED_RIB.title";
	public override string EmbeddedTextureFile => "vfx_familiar_slipped_rib.png";
	public override int PetHp => 22;
}
