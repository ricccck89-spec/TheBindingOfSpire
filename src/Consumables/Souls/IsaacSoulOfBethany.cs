using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Bethany: Gain 3 Energy and make the next Skill card you play this turn trigger 1 additional time.
/// </summary>
public sealed class IsaacSoulOfBethany : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_bethany";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_HOLY;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(3),
		new PowerVar<SoulOfBethanyPower>(1m)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DeepSkyBlue);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		await ConsumableHelpers.ApplyPowerAsync<SoulOfBethanyPower>(choiceContext, Owner.Creature, base.DynamicVars["SoulOfBethanyPower"].BaseValue, Owner.Creature);
		return true;
	}
}
