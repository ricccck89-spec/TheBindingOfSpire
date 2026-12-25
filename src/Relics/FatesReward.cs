using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class FatesReward : FamiliarShooterRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string FamiliarNodeName => "FatesRewardFamiliar";
	public override string EmbeddedTextureFile => "vfx_familiar_fates_reward.png";
	public override int Damage => 0;
	public override int VictorySoulHearts => 3;
	public override int VictoryGold => 10;
}
