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

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// VII - The Chariot: Gain 2 Intangible.
/// </summary>
public sealed class IsaacTarotChariot : IsaacTarotConsumable
{
	public override int ArcanaNumber => 7;
	public override string TarotId => "the_chariot";
	public override string IconFileName => "the_chariot";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<IntangiblePower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<IntangiblePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Silver);
		await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(choiceContext, Owner.Creature, base.DynamicVars["IntangiblePower"].BaseValue, Owner.Creature);
		return true;
	}
}
