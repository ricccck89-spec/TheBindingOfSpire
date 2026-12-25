using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class MyShadow : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "MyShadowFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_my_shadow.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliateDamage => 8;
	public override Color TearColor => new Color(0.25f, 0.20f, 0.32f, 0.96f);
}
