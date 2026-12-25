using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Leech : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LeechFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_leech.png";
	public override int Damage => 5;
	public override int KillHeal => 4;
	public override Color TearColor => new Color(0.85f, 0.15f, 0.25f, 0.96f);
}
