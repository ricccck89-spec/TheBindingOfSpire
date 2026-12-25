using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class JawBone : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "JawBoneFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_jaw_bone.png";
	public override int Damage => 7;
	public override int TurnInterval => 2;
	public override Color TearColor => new Color(0.96f, 0.94f, 0.86f, 0.96f);
}
