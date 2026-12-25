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
/// XIII - Death?: Whenever an enemy dies this combat, heal 5 HP.
/// </summary>
public sealed class IsaacTarotDeathReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 13;
	public override string TarotId => "death_reversed";
	public override string IconFileName => "death_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool CanBeGeneratedInCombat => false;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<TarotDeathReversedPower>(5m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<TarotDeathReversedPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SeaGreen);
		await ConsumableHelpers.ApplyPowerAsync<TarotDeathReversedPower>(choiceContext, Owner.Creature, base.DynamicVars["TarotDeathReversedPower"].BaseValue, Owner.Creature);
		return true;
	}
}
