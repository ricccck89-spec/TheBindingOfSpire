using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SpiderMod : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "SpiderModFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_spider_mod.png";
	public override int Damage => 3;
	public override int PoisonOnHit => 1;
	public override int WeakOnHit => 1;
	public override int WeakChancePercent => 40;
	public override Color TearColor => new Color(0.45f, 0.95f, 0.55f, 0.96f);
}
