using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class HolyWater : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "HolyWaterFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_holy_water.png";
	public override int Damage => 6;
	public override int WeakOnHit => 1;
	public override Color TearColor => new Color(0.55f, 0.88f, 1.0f, 0.96f);
}
