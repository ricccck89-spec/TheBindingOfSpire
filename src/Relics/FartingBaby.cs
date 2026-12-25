using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class FartingBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "FartingBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_farting_baby.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliatePoison => 2;
	public override Color TearColor => new Color(0.55f, 0.90f, 0.35f, 0.96f);
}
