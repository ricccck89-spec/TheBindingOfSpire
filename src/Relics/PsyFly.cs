using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class PsyFly : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PetTitleKey => "PSY_FLY.title";
	public override string EmbeddedTextureFile => "vfx_familiar_psy_fly.png";
	public override int PetHp => 30;
	public override int ThornsAmount => 6;
}
