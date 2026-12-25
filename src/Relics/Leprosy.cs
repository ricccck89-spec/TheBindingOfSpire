using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Leprosy : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "LEPROSY.title";
	public override string EmbeddedTextureFile => "vfx_familiar_leprosy.png";
	public override int PetHp => 22;
	public override int DeathAoeDamage => 10;
}
