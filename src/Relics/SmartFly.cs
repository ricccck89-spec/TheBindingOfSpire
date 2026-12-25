using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SmartFly : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "SmartFlyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_smart_fly.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliateDamage => 8;
	public override Color TearColor => new Color(1.0f, 0.32f, 0.32f, 0.96f);
}
