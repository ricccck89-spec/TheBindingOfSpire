using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class AngryFly : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "AngryFlyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_angry_fly.png";
	public override int Damage => 2;
	public override int Shots => 3;
	public override Color TearColor => new Color(1.0f, 0.25f, 0.20f, 0.96f);
}
