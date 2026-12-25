using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XX - Judgement?: Spend 20 Gold to gain a random Isaac consumable.
/// </summary>
public sealed class IsaacTarotJudgementReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 20;
	public override string TarotId => "judgement_reversed";
	public override string IconFileName => "judgement_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new GoldVar(20)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return Owner.Gold >= base.DynamicVars.Gold.IntValue;
	}

	protected override bool CanExecute(PlayerChoiceContext choiceContext, Creature? target)
	{
		return Owner.Gold >= base.DynamicVars.Gold.IntValue;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		int cost = base.DynamicVars.Gold.IntValue;
		if (!Owner.HasOpenPotionSlots || Owner.Gold < cost)
		{
			return false;
		}
		int lost = await ConsumableHelpers.LoseGoldAsync(Owner, cost);
		if (lost < cost)
		{
			if (lost > 0)
			{
				await ConsumableHelpers.GainGoldAsync(Owner, lost);
			}
			return false;
		}
		bool granted = await ConsumableHelpers.GrantRandomConsumableAsync(Owner);
		if (!granted)
		{
			await ConsumableHelpers.GainGoldAsync(Owner, lost);
			return false;
		}
		return true;
	}
}
