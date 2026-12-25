using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class MongoBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "MongoBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_mongo_baby.png";
	public override int Damage => 6;
	public override Color TearColor => new Color(0.82f, 0.65f, 0.98f, 0.96f);
}
