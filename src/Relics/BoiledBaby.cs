using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BoiledBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BoiledBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_boiled_baby.png";
	public override int Damage => 3;
	public override int Shots => 3;
	public override Color TearColor => new Color(1.0f, 0.55f, 0.30f, 0.96f);
}
