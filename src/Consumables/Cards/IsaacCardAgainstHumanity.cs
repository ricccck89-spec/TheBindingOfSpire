using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// A Card Against Humanity: Flood your Draw Pile with 9 random Ethereal Common cards and draw +3 cards per turn for 2 turns.
/// </summary>
public sealed class IsaacCardAgainstHumanity : IsaacStandardCardConsumable
{
	public override string IconFileName => "card_against_humanity";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new CardsVar(9),
		new PowerVar<CardAgainstHumanityDrawPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<CardAgainstHumanityDrawPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SaddleBrown);
		await ConsumableHelpers.AddTempEtherealCommonCardsToDrawAsync(choiceContext, Owner, base.DynamicVars.Cards.IntValue);
		await ConsumableHelpers.ApplyPowerAsync<CardAgainstHumanityDrawPower>(
			choiceContext,
			Owner.Creature,
			base.DynamicVars["CardAgainstHumanityDrawPower"].BaseValue,
			Owner.Creature);
		return true;
	}
}
