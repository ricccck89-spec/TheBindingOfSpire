using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class ObsessedFan : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "ObsessedFanFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_obsessed_fan.png";
	public override int Damage => 6;
	public override bool HitLowestHp => true;
	public override Color TearColor => new Color(0.25f, 0.25f, 0.30f, 0.96f);
}
