using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilPortal : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "LilPortalFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_portal.png";
	public override int Damage => 0;
	public override int VictoryGold => 12;
}
