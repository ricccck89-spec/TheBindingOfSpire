using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class RuneBag : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "RuneBagFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_rune_bag.png";
	public override int Damage => 0;
	public override int VictoryGold => 20;
}
