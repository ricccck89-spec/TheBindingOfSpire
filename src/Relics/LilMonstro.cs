using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilMonstro : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LilMonstroFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_monstro.png";
	public override int Damage => 4;
	public override int Shots => 4;
	public override int TurnInterval => 2;
	public override Color TearColor => new Color(0.95f, 0.42f, 0.42f, 0.96f);
}
