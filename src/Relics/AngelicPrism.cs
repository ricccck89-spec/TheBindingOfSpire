using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class AngelicPrism : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "ANGELIC_PRISM.title";
	public override string EmbeddedTextureFile => "vfx_familiar_angelic_prism.png";
	public override int PetHp => 16;
	public override int TurnAttackDamage => 5;
	public override bool TurnAttackUnblockable => true;
}
