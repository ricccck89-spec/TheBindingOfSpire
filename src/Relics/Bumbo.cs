using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Bumbo : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "BumboFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_bumbo.png";
	public override int Damage => 6;
	public override int VictoryGold => 15;
	public override Color TearColor => new Color(0.95f, 0.78f, 0.25f, 0.96f);
}
