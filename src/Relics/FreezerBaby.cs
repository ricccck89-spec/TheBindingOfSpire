using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class FreezerBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "FreezerBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_freezer_baby.png";
	public override int Damage => 4;
	public override int WeakOnHit => 1;
	public override int WeakChancePercent => 50;
	public override Color TearColor => new Color(0.55f, 0.92f, 1.0f, 0.96f);
}
