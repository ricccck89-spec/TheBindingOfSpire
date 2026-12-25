using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class FruityPlum : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "FruityPlumFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_fruity_plum.png";
	public override int Damage => 4;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(0.92f, 0.42f, 0.82f, 0.96f);
}
