using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class CubeBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "CubeBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_cube_baby.png";
	public override int Damage => 5;
	public override int WeakOnHit => 1;
	public override Color TearColor => new Color(0.65f, 0.94f, 1.0f, 0.96f);
}
