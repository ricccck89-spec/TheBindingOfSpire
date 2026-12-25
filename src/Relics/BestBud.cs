using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BestBud : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "BEST_BUD.title";
	public override string EmbeddedTextureFile => "vfx_familiar_best_bud.png";
	public override int PetHp => 18;
	public override int ThornsAmount => 6;
}
