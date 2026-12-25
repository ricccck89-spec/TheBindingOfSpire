using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BuddyInABox : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BuddyInABoxFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_buddy_in_a_box.png";
	public override int Damage => 5;
	public override Color TearColor => new Color(0.95f, 0.72f, 0.95f, 0.96f);
}
