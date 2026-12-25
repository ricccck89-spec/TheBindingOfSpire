using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilHaunt : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LilHauntFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_haunt.png";
	public override int Damage => 5;
	public override int WeakOnHit => 1;
	public override Color TearColor => new Color(0.85f, 0.90f, 1.0f, 0.88f);
}
