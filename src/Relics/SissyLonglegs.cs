using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SissyLonglegs : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "SissyLonglegsFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_sissy_longlegs.png";
	public override int Damage => 5;
	public override Color TearColor => new Color(0.45f, 0.72f, 1.0f, 0.96f);
}
