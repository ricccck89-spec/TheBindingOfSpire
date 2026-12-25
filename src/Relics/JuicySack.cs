using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class JuicySack : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "JuicySackFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_juicy_sack.png";
	public override int Damage => 3;
	public override int WeakOnHit => 1;
	public override int WeakChancePercent => 40;
	public override int VictoryHeal => 3;
	public override Color TearColor => new Color(0.95f, 0.85f, 0.35f, 0.96f);
}
