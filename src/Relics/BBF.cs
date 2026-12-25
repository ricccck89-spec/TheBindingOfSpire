using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BBF : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string FamiliarNodeName => "BBFFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_bbf.png";
	public override int Damage => 18;
	public override int TurnInterval => 3;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(1.0f, 0.50f, 0.20f, 0.96f);
}
