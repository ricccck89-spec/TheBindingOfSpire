using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class MultidimensionalBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "MultidimensionalBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_multidimensional_baby.png";
	public override int Damage => 4;
	public override int Shots => 2;
	public override Color TearColor => new Color(0.55f, 0.95f, 1.0f, 0.85f);
}
