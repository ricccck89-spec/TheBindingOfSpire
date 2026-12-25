using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// IX - The Hermit?: Lose 50% of current Gold; gain 1 Block per 10 Gold lost (up to 40 Block).
/// </summary>
public sealed class IsaacTarotHermitReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 9;
	public override string TarotId => "the_hermit_reversed";
	public override string IconFileName => "the_hermit_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("MaxBlock", 40)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.Static(StaticHoverTip.Block)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return Owner.Gold >= 20;
	}

	protected override bool CanExecute(PlayerChoiceContext choiceContext, Creature? target)
	{
		return Owner.Gold >= 20;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (Owner.Gold < 20)
		{
			return false;
		}
		int goldToLose = Owner.Gold / 2;
		int lost = await ConsumableHelpers.LoseGoldAsync(Owner, goldToLose);
		int block = Math.Min(base.DynamicVars["MaxBlock"].IntValue, lost / 10);
		if (block > 0)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
			await ConsumableHelpers.GainBlockAsync(Owner.Creature, block);
		}
		return lost > 0;
	}
}
