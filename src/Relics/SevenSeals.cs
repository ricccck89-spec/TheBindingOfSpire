using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SevenSeals : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "SevenSealsFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_seven_seals.png";
	public override int Damage => 6;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(1.0f, 0.35f, 0.25f, 0.96f);
}
