using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LittleChad : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "LittleChadFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_little_chad.png";
	public override int Damage => 0;
	public override int VictoryHeal => 5;
}
