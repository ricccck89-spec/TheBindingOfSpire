using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Hushy : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "HUSHY.title";
	public override string EmbeddedTextureFile => "vfx_familiar_hushy.png";
	public override int PetHp => 36;
}
