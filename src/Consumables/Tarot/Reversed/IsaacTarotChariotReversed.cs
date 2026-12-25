using System.Collections.Generic;
using System.Threading.Tasks;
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
/// VII - The Chariot?: Gain 4 Energy this turn, but you cannot gain Block from cards this turn.
/// </summary>
public sealed class IsaacTarotChariotReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 7;
	public override string TarotId => "the_chariot_reversed";
	public override string IconFileName => "the_chariot_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(4),
		new PowerVar<NoBlockPower>(1m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<NoBlockPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.OrangeRed);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		await ConsumableHelpers.ApplyPowerAsync<NoBlockPower>(choiceContext, Owner.Creature, base.DynamicVars["NoBlockPower"].BaseValue, Owner.Creature);
		return true;
	}
}
