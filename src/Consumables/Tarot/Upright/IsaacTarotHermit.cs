using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// IX - The Hermit: Gain 30 Gold.
/// </summary>
public sealed class IsaacTarotHermit : IsaacTarotConsumable
{
	public override int ArcanaNumber => 9;
	public override string TarotId => "the_hermit";
	public override string IconFileName => "the_hermit";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new GoldVar(30)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		return true;
	}
}
