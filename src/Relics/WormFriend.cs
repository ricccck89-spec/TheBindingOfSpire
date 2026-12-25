using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class WormFriend : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "WormFriendFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_worm_friend.png";
	public override int Damage => 4;
	public override int VulnerableOnHit => 1;
	public override Color TearColor => new Color(0.82f, 0.55f, 0.55f, 0.96f);
}
