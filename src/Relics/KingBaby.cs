using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class KingBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "KingBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_king_baby.png";
	public override int Damage => 6;
	public override Color TearColor => new Color(1.0f, 0.88f, 0.35f, 0.96f);
}
