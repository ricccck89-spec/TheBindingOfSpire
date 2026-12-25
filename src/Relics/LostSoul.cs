using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LostSoul : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "LostSoulFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lost_soul.png";
	public override int Damage => 0;
	public override int VictoryGold => 22;
	public override int VictorySoulHearts => 6;
}
