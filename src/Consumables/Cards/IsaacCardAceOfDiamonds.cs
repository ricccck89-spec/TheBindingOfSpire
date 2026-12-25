using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Ace of Diamonds: Gain 50 Gold.
/// </summary>
public sealed class IsaacCardAceOfDiamonds : IsaacStandardCardConsumable
{
	public override string IconFileName => "ace_of_diamonds";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new GoldVar(50) };

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		return true;
	}
}
