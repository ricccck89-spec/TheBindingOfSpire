using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class MysteryEgg : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "MysteryEggFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_mystery_egg.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliateDamage => 6;
	public override Color TearColor => new Color(0.95f, 0.55f, 0.85f, 0.96f);
}
