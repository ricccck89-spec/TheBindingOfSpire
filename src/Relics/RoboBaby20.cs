using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class RoboBaby20 : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "RoboBaby20Familiar";
	public override string EmbeddedTextureFile => "vfx_familiar_robo_baby_2.png";
	public override int Damage => 8;
	public override bool HitLowestHp => true;
	public override bool Unblockable => true;
	public override Color TearColor => new Color(1.0f, 0.30f, 0.30f, 0.98f);
}
