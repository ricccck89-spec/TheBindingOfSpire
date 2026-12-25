using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class MomsRazor : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "MOMS_RAZOR.title";
	public override string EmbeddedTextureFile => "vfx_familiar_moms_razor.png";
	public override int PetHp => 18;
	public override int ThornsAmount => 5;
}
