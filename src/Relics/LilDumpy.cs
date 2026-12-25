using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class LilDumpy : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "LilDumpyFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_lil_dumpy.png";
	public override int Damage => 0;
	public override bool IsDamageRetaliate => true;
	public override int RetaliatePoison => 2;
	public override int SelfBlockOnTurn => 3;
	public override Color TearColor => new Color(0.65f, 0.92f, 0.42f, 0.96f);
}
