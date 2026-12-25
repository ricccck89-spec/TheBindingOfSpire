using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class CainsOtherEye : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "CainsOtherEyeFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_cains_other_eye.png";
	public override int Damage => 6;
	public override Color TearColor => new Color(0.98f, 0.30f, 0.30f, 0.96f);
}
