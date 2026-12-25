using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class YoListen : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "YoListenFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_yo_listen.png";
	public override int Damage => 0;
	public override int VictoryGold => 15;
}
