using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class ThePeeper : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "ThePeeperFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_the_peeper.png";
	public override int Damage => 6;
	public override Color TearColor => new Color(0.95f, 0.38f, 0.38f, 0.96f);
}
