using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class KeyBum : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "KeyBumFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_key_bum.png";
	public override int Damage => 0;
	public override int VictorySoulHearts => 4;
	public override int VictoryGold => 10;
}
