using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// 0 - The Fool?: Lose 20% of current HP (non-lethal) and add 3 random Colorless Ethereal cards to your hand.
/// </summary>
public sealed class IsaacTarotFoolReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 0;
	public override string TarotId => "the_fool_reversed";
	public override string IconFileName => "the_fool_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(3)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return Owner.Creature.CurrentHp > 1;
	}

	protected override bool CanExecute(PlayerChoiceContext choiceContext, Creature? target)
	{
		return Owner.Creature.CurrentHp > 1;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		int currentHp = Owner.Creature.CurrentHp;
		if (currentHp <= 1)
		{
			return false;
		}
		int hpLoss = Math.Min(Math.Max(1, (int)Math.Ceiling(currentHp * 0.20)), currentHp - 1);
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Purple);
		await ConsumableHelpers.LoseHpNonLethalAsync(choiceContext, Owner.Creature, hpLoss);
		await ConsumableHelpers.GrantRandomColorlessEtherealCardsAsync(choiceContext, Owner, base.DynamicVars.Cards.IntValue);
		return true;
	}
}
