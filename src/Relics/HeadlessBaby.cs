using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class HeadlessBaby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "HeadlessBabyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_headless_baby.png";
	public override int Damage => 3;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(0.90f, 0.18f, 0.22f, 0.95f);
}
