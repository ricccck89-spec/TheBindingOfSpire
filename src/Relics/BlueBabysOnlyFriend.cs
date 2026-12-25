using Godot;
using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BlueBabysOnlyFriend : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "BlueBabysOnlyFriendFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_blue_babys_only_friend.png";
	public override int Damage => 4;
	public override bool AoeAll => true;
	public override Color TearColor => new Color(0.45f, 0.78f, 1.0f, 0.92f);
}
