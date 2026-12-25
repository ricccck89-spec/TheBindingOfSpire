using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class GBBug : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "GBBugFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_gb_bug.png";
	public override int Damage => 6;
	public override int WeakOnHit => 1;
	public override int WeakChancePercent => 50;
	public override Color TearColor => new Color(0.95f, 0.35f, 0.95f, 0.96f);
}
