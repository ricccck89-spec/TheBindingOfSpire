using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XV - The Devil?: Gain 6 Strength, but lose 5 HP at the end of each turn for the rest of combat.
/// </summary>
public sealed class IsaacTarotDevilReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 15;
	public override string TarotId => "the_devil_reversed";
	public override string IconFileName => "the_devil_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(6m),
		new PowerVar<TarotDevilReversedPower>(5m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkRed);
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
		await ConsumableHelpers.ApplyPowerAsync<TarotDevilReversedPower>(choiceContext, Owner.Creature, base.DynamicVars["TarotDevilReversedPower"].BaseValue, Owner.Creature);
		return true;
	}
}
