using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class CubeOfMeat : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "CUBE_OF_MEAT.title";
	public override string EmbeddedTextureFile => "vfx_familiar_cube_of_meat.png";
	public override int PetHp => 28;
	public override int ThornsAmount => 4;
}
