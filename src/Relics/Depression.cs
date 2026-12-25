using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class Depression : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "DepressionFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_depression.png";
	public override int Damage => 8;
	public override bool Unblockable => true;
	public override Color TearColor => new Color(0.52f, 0.72f, 1.0f, 0.96f);
}
