using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Abel : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "AbelFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_abel.png";
	public override int Damage => 3;
	public override Color TearColor => new Color(0.85f, 0.85f, 0.95f, 0.96f);
}
