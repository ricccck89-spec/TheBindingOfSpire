using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilSpewer : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LilSpewerFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_spewer.png";
	public override int Damage => 4;
	public override int PoisonOnHit => 3;
	public override Color TearColor => new Color(0.45f, 0.95f, 0.38f, 0.96f);
}
