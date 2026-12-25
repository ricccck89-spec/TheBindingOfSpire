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
/// XII - The Hanged Man?: First Attack card played each turn repeats 1 extra time, dealing 50% damage.
/// </summary>
public sealed class IsaacTarotHangedManReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 12;
	public override string TarotId => "the_hanged_man_reversed";
	public override string IconFileName => "the_hanged_man_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<TarotHangedManReversedPower>(1m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<TarotHangedManReversedPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Cyan);
		await ConsumableHelpers.ApplyPowerAsync<TarotHangedManReversedPower>(choiceContext, Owner.Creature, base.DynamicVars["TarotHangedManReversedPower"].BaseValue, Owner.Creature);
		return true;
	}
}
