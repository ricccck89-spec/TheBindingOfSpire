using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BigChubby : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BigChubbyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_big_chubby.png";
	public override int Damage => 5;
	public override int SelfBlockOnTurn => 5;
	public override Color TearColor => new Color(0.95f, 0.65f, 0.62f, 0.96f);
}
