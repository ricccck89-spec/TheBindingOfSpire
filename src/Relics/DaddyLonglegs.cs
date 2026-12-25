using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class DaddyLonglegs : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "DaddyLonglegsFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_daddy_longlegs.png";
	public override int Damage => 12;
	public override Color TearColor => new Color(0.35f, 0.30f, 0.38f, 0.98f);
}
