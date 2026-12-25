using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Shade : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "ShadeFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_shade.png";
	public override int Damage => 7;
	public override Color TearColor => new Color(0.20f, 0.18f, 0.28f, 0.94f);
}
