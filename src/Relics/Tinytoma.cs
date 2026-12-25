using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Tinytoma : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "TINYTOMA.title";
	public override string EmbeddedTextureFile => "vfx_familiar_tinytoma.png";
	public override int PetHp => 20;
	public override int DeathAoeDamage => 10;
}
