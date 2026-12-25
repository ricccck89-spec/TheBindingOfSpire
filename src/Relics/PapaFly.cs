using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class PapaFly : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "PapaFlyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_papa_fly.png";
	public override int Damage => 6;
	public override Color TearColor => new Color(0.75f, 0.65f, 0.58f, 0.96f);
}
