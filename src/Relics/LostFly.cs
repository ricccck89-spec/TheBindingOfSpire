using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LostFly : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "LostFlyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lost_fly.png";
	public override int Damage => 4;
	public override Color TearColor => new Color(0.95f, 0.35f, 0.35f, 0.96f);
}
