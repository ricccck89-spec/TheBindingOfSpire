using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilDelirium : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "LilDeliriumFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_delirium.png";
	public override int Damage => 6;
	public override int WeakOnHit => 1;
	public override int WeakChancePercent => 40;
	public override Color TearColor => new Color(1f, 0.95f, 0.75f, 0.96f);
}
