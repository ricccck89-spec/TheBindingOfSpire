using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BallOfBandages : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "BALL_OF_BANDAGES.title";
	public override string EmbeddedTextureFile => "vfx_familiar_ball_of_bandages.png";
	public override int PetHp => 28;
	public override int ThornsAmount => 4;
}
