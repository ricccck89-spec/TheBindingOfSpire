using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class HaloOfFlies : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "HALO_OF_FLIES.title";
	public override string EmbeddedTextureFile => "vfx_familiar_halo_of_flies.png";
	public override int PetHp => 18;
	public override int PetCount => 2;
}
