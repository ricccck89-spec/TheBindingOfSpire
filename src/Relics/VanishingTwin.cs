using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class VanishingTwin : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "VanishingTwinFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_vanishing_twin.png";
	public override int Damage => 0;
	public override int BossVulnerableOnStart => 2;
}
