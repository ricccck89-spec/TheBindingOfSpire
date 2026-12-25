using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Cancer : RelicModel
{
	private bool _shieldActivated;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHeart", 3m)
	};

	public override async Task AfterObtained()
	{
		Flash();
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHeart"].IntValue);
	}

	public override Task BeforeCombatStart()
	{
		_shieldActivated = false;
		base.Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		if (_shieldActivated && target == base.Owner?.Creature && amount > 1m && !props.HasFlag(ValueProp.Unblockable))
		{
			return Math.Max(1m, Math.Floor(amount / 2m));
		}
		return amount;
	}

	public override Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (!_shieldActivated
			&& CombatManager.Instance.IsInProgress
			&& target == base.Owner?.Creature
			&& result.UnblockedDamage > 0
			&& !props.HasFlag(ValueProp.Unblockable))
		{
			_shieldActivated = true;
			base.Status = RelicStatus.Active;
			Flash();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_shieldActivated = false;
		base.Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}
}
