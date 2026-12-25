using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilLoki : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LilLokiFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_loki.png";
	public override int Damage => 6;
	public override int TurnInterval => 2;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(1.0f, 0.35f, 0.35f, 0.96f);
}
