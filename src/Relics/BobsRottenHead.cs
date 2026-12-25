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
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class BobsRottenHead : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AnyEnemy;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new RelicChargeVar(2m) };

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

	public BobsRottenHead()
	{
		_currentCharge = 2;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Creature? target = null;
		if (playerChoiceContext is GameActionPlayerChoiceContext gctx && gctx.Action is Actions.ActivateRelicCmdAction cra && cra.TargetCreature != null && cra.TargetCreature.IsEnemy && cra.TargetCreature.IsAlive)
		{
			target = cra.TargetCreature;
		}
		target ??= enemies[0];
		ConsumeCharge();
		Flash();
		await IsaacAttackVfx.PlayBobsRottenHeadThrowAsync(base.Owner.Creature, target);
		if (target.IsAlive)
		{
			await CreatureCmd.Damage(playerChoiceContext, target, 22m, ValueProp.Unpowered, null);
			if (target.IsAlive)
			{
				await PowerCmd.Apply<PoisonPower>(playerChoiceContext, target, 8m, base.Owner.Creature, null);
			}
		}
		foreach (Creature other in enemies.Where((Creature e) => e != target && e.IsAlive))
		{
			await CreatureCmd.Damage(playerChoiceContext, other, 10m, ValueProp.Unpowered, null);
			if (other.IsAlive)
			{
				await PowerCmd.Apply<PoisonPower>(playerChoiceContext, other, 4m, base.Owner.Creature, null);
			}
		}
	}
}
