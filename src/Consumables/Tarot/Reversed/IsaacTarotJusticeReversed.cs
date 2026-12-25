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
/// VIII - Justice?: Gain 3 random resources (Gold/Energy/Draw/Block), and apply 2 Weak to yourself.
/// </summary>
public sealed class IsaacTarotJusticeReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 8;
	public override string TarotId => "justice_reversed";
	public override string IconFileName => "justice_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Rolls", 3),
		new PowerVar<WeakPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkGoldenrod);
		int rolls = base.DynamicVars["Rolls"].IntValue;
		for (int i = 0; i < rolls; i++)
		{
			await ConsumableHelpers.TriggerJusticeRandomResourceAsync(choiceContext, Owner);
		}
		await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, Owner.Creature, base.DynamicVars["WeakPower"].BaseValue, Owner.Creature);
		return true;
	}
}
