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

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Huge Growth: Gain 5 Strength and 3 Dexterity for 2 turns.
/// </summary>
public sealed class IsaacCardHugeGrowth : IsaacStandardCardConsumable
{
	public override string IconFileName => "huge_growth";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(5m),
		new PowerVar<DexterityPower>(3m),
		new IntVar("Turns", 2)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.ForestGreen);
		await ConsumableHelpers.ApplyTemporaryStatsAsync(
			choiceContext,
			Owner.Creature,
			base.DynamicVars["Turns"].IntValue,
			base.DynamicVars.Strength.IntValue,
			base.DynamicVars.Dexterity.IntValue);
		return true;
	}
}
