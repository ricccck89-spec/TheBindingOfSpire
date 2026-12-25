using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Virgo : RelicModel
{
	private int _triggersLeft = 2;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => CombatManager.Instance?.IsInProgress == true;

	public override int DisplayAmount => _triggersLeft;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Chance", 33m),
		new IntVar("MaxTriggers", 2m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<IntangiblePower>()
	};

	public override Task BeforeCombatStart()
	{
		_triggersLeft = base.DynamicVars["MaxTriggers"].IntValue;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource)
	{
		if (_triggersLeft <= 0
			|| !CombatManager.Instance.IsInProgress
			|| target != base.Owner?.Creature
			|| result.UnblockedDamage <= 0
			|| dealer == null
			|| !dealer.IsEnemy
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		if (base.Owner.RunState.Rng.Niche.NextInt(0, 100) < base.DynamicVars["Chance"].IntValue)
		{
			_triggersLeft--;
			if (_triggersLeft <= 0)
			{
				base.Status = RelicStatus.Disabled;
			}
			InvokeDisplayAmountChanged();
			Flash();
			decimal intangibleAmount = (base.Owner.Creature.CombatState?.CurrentSide == CombatSide.Enemy) ? 2m : 1m;
			await PowerCmd.Apply<IntangiblePower>(choiceContext, base.Owner.Creature, intangibleAmount, base.Owner.Creature, null);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_triggersLeft = 0;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
