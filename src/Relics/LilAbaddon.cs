using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilAbaddon : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "LilAbaddonFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_abaddon.png";
	public override int Damage => 14;
	public override int TurnInterval => 2;
	public override bool AoeAll => true;
	public override bool Unblockable => true;
	public override Color TearColor => new Color(0.14f, 0.05f, 0.12f, 0.98f);
}
