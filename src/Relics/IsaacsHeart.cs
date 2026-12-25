using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class IsaacsHeart : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "ISAACS_HEART.title";
	public override string EmbeddedTextureFile => "vfx_familiar_isaacs_heart.png";
	public override int PetHp => 32;
}
