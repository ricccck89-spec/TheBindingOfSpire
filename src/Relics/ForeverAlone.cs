using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class ForeverAlone : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "FOREVER_ALONE.title";
	public override string EmbeddedTextureFile => "vfx_familiar_forever_alone.png";
	public override int PetHp => 16;
	public override int TurnAttackDamage => 5;
}
