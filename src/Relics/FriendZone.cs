using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class FriendZone : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PetTitleKey => "FRIEND_ZONE.title";
	public override string EmbeddedTextureFile => "vfx_familiar_friend_zone.png";
	public override int PetHp => 16;
	public override int TurnAttackDamage => 4;
}
