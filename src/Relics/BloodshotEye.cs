using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BloodshotEye : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BloodshotEyeFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_bloodshot_eye.png";
	public override int Damage => 5;
	public override Color TearColor => new Color(0.98f, 0.25f, 0.25f, 0.96f);
}
