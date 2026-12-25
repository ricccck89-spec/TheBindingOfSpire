using MegaCrit.Sts2.Core.Entities.Relics;

namespace BindingOfTheSpire.Relics;

public class BotFly : FamiliarTankRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PetTitleKey => "BOT_FLY.title";
	public override string EmbeddedTextureFile => "vfx_familiar_bot_fly.png";
	public override int PetHp => 20;
	public override int TurnAttackDamage => 4;
	public override bool TurnAttackUnblockable => true;
}
