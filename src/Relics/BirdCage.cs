using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BirdCage : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BirdCageFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_bird_cage.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliateDamage => 10;
	public override Color TearColor => new Color(0.92f, 0.65f, 0.42f, 0.96f);
}
