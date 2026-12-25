using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class TammysHead : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new RelicChargeVar(1m),
		new DamageVar(16m, ValueProp.Unpowered)
	};

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public TammysHead()
	{
		_currentCharge = 1;
	}

	public async Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}

		ConsumeCharge();
		Flash();
		IsaacAttackVfx.PlayTammysHeadBarrage(base.Owner.Creature);

		int str = base.Owner.Creature.GetPowerAmount<StrengthPower>();
		decimal dmg = base.DynamicVars.Damage.BaseValue + Math.Max(0, str) * 2m;
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				await CreatureCmd.Damage(playerChoiceContext, enemy, dmg, ValueProp.Unpowered, null);
			}
		}
	}
}
