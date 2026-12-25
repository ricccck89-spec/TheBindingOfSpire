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

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of the Lost: Gain 2 Intangible and 3 Energy, but take 50% increased attack damage for 2 turns.
/// </summary>
public sealed class IsaacSoulOfTheLost : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_lost";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<IntangiblePower>(2m),
		new EnergyVar(3),
		new PowerVar<SoulOfTheLostVulnPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<IntangiblePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.GhostWhite);
		await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(choiceContext, Owner.Creature, base.DynamicVars["IntangiblePower"].BaseValue, Owner.Creature);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		await ConsumableHelpers.ApplyPowerAsync<SoulOfTheLostVulnPower>(choiceContext, Owner.Creature, base.DynamicVars["SoulOfTheLostVulnPower"].BaseValue, Owner.Creature);
		return true;
	}
}
