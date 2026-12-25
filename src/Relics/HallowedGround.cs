using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class HallowedGround : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "HallowedGroundFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_hallowed_ground.png";
	public override int Damage => 0;
	public override int SelfBlockOnTurn => 6;
}
