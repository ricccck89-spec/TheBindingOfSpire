using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LittleChubby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LittleChubbyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_little_chubby.png";
	public override int Damage => 4;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(0.95f, 0.72f, 0.68f, 0.96f);
}
