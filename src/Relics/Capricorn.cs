using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class Capricorn : RelicModel
{
	private bool _grantedFirstTurnEnergy;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new MaxHpVar(5m),
		new PowerVar<StrengthPower>(1m),
		new PowerVar<DexterityPower>(1m),
		new EnergyVar(1)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>(),
		HoverTipFactory.ForEnergy(this)
	};

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars.MaxHp.BaseValue);
	}

	public override async Task BeforeCombatStart()
	{
		_grantedFirstTurnEnergy = false;
		Flash();
		await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["StrengthPower"].BaseValue, base.Owner.Creature, null);
		await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars["DexterityPower"].BaseValue, base.Owner.Creature, null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != base.Owner || _grantedFirstTurnEnergy)
		{
			return;
		}
		ICombatState? combatState = player.Creature.CombatState;
		if (combatState != null && combatState.RoundNumber == 1)
		{
			_grantedFirstTurnEnergy = true;
			Flash();
			await PlayerCmd.GainEnergy(base.DynamicVars.Energy.BaseValue, base.Owner);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_grantedFirstTurnEnergy = false;
		return Task.CompletedTask;
	}
}
