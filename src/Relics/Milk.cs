using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Milk : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "MilkFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_milk.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliateStrength => 2;
	public override int RetaliateMaxTriggers => 1;
	public override Color TearColor => new Color(1f, 1f, 1f, 0.96f);
}
