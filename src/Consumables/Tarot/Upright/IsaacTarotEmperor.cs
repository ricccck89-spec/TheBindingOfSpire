using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// IV - The Emperor: Immediately win the current non-Boss combat and claim normal combat rewards.
/// </summary>
public sealed class IsaacTarotEmperor : IsaacTarotConsumable
{
	public override int ArcanaNumber => 4;
	public override string TarotId => "the_emperor";
	public override string IconFileName => "the_emperor";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override bool CanUseAdditionalCheck()
	{
		return !ConsumableHelpers.IsBossCombat(Owner);
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		return ConsumableHelpers.EndCurrentCombatWithRewardsAsync(Owner);
	}
}
