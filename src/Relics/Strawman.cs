using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Strawman : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "STRAWMAN.title";
	public override string EmbeddedTextureFile => "vfx_familiar_strawman.png";
	public override int PetHp => 26;
	public override int TurnAttackDamage => 5;
}
