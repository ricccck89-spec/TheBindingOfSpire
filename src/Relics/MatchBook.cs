using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class MatchBook : RelicModel
{
	private bool _grantedTurnOne;

	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulGain", 6m),
		new GoldVar(30),
		new EnergyVar(1)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.ForEnergy(this)
	};

	public override async Task AfterObtained()
	{
		if (base.Owner == null)
		{
			return;
		}
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_FLAME_BURST, 0.50f);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulGain"].IntValue);
		bool added = await ConsumableHelpers.GrantRandomConsumableAsync(base.Owner);
		if (!added)
		{
			await PlayerCmd.GainGold(base.DynamicVars.Gold.BaseValue, base.Owner);
		}
	}

	public override Task BeforeCombatStart()
	{
		_grantedTurnOne = false;
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side != base.Owner?.Creature?.Side || _grantedTurnOne)
		{
			return;
		}
		_grantedTurnOne = true;
		Flash();
		await PlayerCmd.GainEnergy(base.DynamicVars.Energy.BaseValue, base.Owner);
	}
}
