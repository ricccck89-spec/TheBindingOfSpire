using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Finger : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "FingerFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_finger.png";
	public override int Damage => 7;
	public override bool Unblockable => true;
	public override Color TearColor => new Color(0.95f, 0.85f, 0.72f, 0.96f);
}
