using MegaCrit.Sts2.Core.Entities.Players;

namespace BindingOfTheSpire.Hooks;

public interface ISoulShieldGainListener
{
	int BeforeGainSoulHeart(Player player, int amount);
}
