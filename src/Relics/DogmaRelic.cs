using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Exclusive relic granted when shattering Dogma's TV (Phase 1 -> Phase 2): "Living in the Light!"
/// On pickup: heals 12 HP; if obtained mid-combat, immediately grants 2 Flight and 1 Strength.
/// At the start of each subsequent combat: grants 2 Flight and 1 Strength.
/// </summary>
public class DogmaRelic : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[3]
	{
		new HealVar(12m),
		new PowerVar<FlightPower>(2m),
		new PowerVar<StrengthPower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[2]
	{
		HoverTipFactory.FromPower<FlightPower>(),
		HoverTipFactory.FromPower<StrengthPower>()
	};

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars.Heal.BaseValue);
		if (base.Owner.Creature?.CombatState != null)
		{
			await GrantLightBuffs();
		}
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		await GrantLightBuffs();
	}

	private async Task GrantLightBuffs()
	{
		ThrowingPlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
		await PowerCmd.Apply<FlightPower>(ctx, base.Owner.Creature, base.DynamicVars["FlightPower"].BaseValue, base.Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(ctx, base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
	}
}
