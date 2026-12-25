using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class TheIntruder : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "TheIntruderFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_the_intruder.png";
	public override int Damage => 5;
	public override int WeakOnHit => 1;
	public override Color TearColor => new Color(0.35f, 0.28f, 0.36f, 0.96f);
}
