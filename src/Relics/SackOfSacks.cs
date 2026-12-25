using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SackOfSacks : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "SackOfSacksFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_sack_of_sacks.png";
	public override int Damage => 0;
	public override int VictoryGold => 15;
	public override int VictorySoulHearts => 2;
}
