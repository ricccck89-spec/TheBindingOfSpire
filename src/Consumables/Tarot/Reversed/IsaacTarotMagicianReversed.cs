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

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// I - The Magician?: Gain 3 turns of Counter (deal 8 damage back when attacked).
/// </summary>
public sealed class IsaacTarotMagicianReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 1;
	public override string TarotId => "the_magician_reversed";
	public override string IconFileName => "the_magician_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<TarotCounterPower>(3m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<TarotCounterPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkViolet);
		await ConsumableHelpers.ApplyPowerAsync<TarotCounterPower>(choiceContext, Owner.Creature, base.DynamicVars["TarotCounterPower"].BaseValue, Owner.Creature);
		return true;
	}
}
