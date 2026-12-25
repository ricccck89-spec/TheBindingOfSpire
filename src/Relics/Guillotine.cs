using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Guillotine : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "GUILLOTINE.title";
	public override string EmbeddedTextureFile => "vfx_familiar_guillotine.png";
	public override int PetHp => 20;
	public override int TurnAttackDamage => 6;
}
