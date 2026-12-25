using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BumFriend : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string FamiliarNodeName => "BumFriendFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_bum_friend.png";
	public override int Damage => 0;
	public override int VictoryHeal => 4;
	public override int VictoryGold => 8;
}
