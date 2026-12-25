using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class HarlequinBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "HarlequinBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_harlequin_baby.png";
	public override int Damage => 3;
	public override int Shots => 2;
	public override Color TearColor => new Color(0.95f, 0.85f, 1.0f, 0.96f);
}
