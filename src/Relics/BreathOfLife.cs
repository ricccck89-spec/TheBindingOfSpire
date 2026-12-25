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
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class BreathOfLife : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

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

	public BreathOfLife()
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
		ConsumeCharge();
		base.Status = RelicStatus.Active;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ANGEL_BLAST_1, 0.68f);
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count > 0)
		{
			Creature target = enemies[base.Owner.RunState.Rng.CombatTargets.NextInt(enemies.Count)];
			IsaacAttackVfx.PlayRevelationBeam(new List<Creature> { target });
			await CreatureCmd.Damage(playerChoiceContext, target, 18m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}
	}

	public override Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Player && base.Status == RelicStatus.Active)
		{
			base.Status = RelicStatus.Normal;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		await base.AfterCombatEnd(room);
		base.Status = RelicStatus.Normal;
	}

	public override decimal ModifyHpLostAfterOsty(Creature target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, DamagePreviewTiming timing)
	{
		return (target == base.Owner?.Creature && base.Status == RelicStatus.Active && (props & ValueProp.Unblockable) == 0)
			? 0m
			: amount;
	}
}
