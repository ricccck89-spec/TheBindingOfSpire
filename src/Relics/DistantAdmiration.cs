using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class DistantAdmiration : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "DISTANT_ADMIRATION.title";
	public override string EmbeddedTextureFile => "vfx_familiar_distant_admiration.png";
	public override int PetHp => 14;
	public override int TurnAttackDamage => 6;
}
