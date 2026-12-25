using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilGurdy : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "LilGurdyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_gurdy.png";
	public override int Damage => 10;
	public override int TurnInterval => 2;
	public override Color TearColor => new Color(0.95f, 0.58f, 0.58f, 0.96f);
}
