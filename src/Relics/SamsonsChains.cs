using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class SamsonsChains : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "SamsonsChainsFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_samsons_chains.png";
	public override int Damage => 3;
	public override int SelfBlockOnTurn => 4;
	public override Color TearColor => new Color(0.65f, 0.65f, 0.70f, 0.96f);
}
