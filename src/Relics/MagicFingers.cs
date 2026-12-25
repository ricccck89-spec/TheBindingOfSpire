using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Vfx.Utilities;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class MagicFingers : RelicModel, IClickableRelic
{
	public const int GoldCost = 12;
	public const int MaxUsesPerTurn = 3;
	public const int BaseDamage = 8;
	public const int DamageStepPerUse = 4;
	public const int KillGoldRefund = 6;

	private bool _isPlayerTurn;
	private int _usesThisTurn;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AllEnemies;

	public override bool ShowCounter => _isPlayerTurn;

	public override int DisplayAmount => Math.Max(0, MaxUsesPerTurn - _usesThisTurn);

	public bool CanUseThisTurn =>
		_isPlayerTurn
		&& _usesThisTurn < MaxUsesPerTurn
		&& Owner != null
		&& Owner.Gold >= GoldCost;

	public bool Activated => CanUseThisTurn;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Cost", GoldCost),
		new DamageVar(BaseDamage, ValueProp.Unblockable | ValueProp.Unpowered),
		new IntVar("DamageStep", DamageStepPerUse),
		new IntVar("MaxUses", MaxUsesPerTurn),
		new IntVar("Refund", KillGoldRefund)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	public void PrepareForExternalTrigger()
	{
		_isPlayerTurn = true;
		_usesThisTurn = 0;
		SyncVars();
	}

	private int ComputeCurrentDamage()
	{
		int strength = Owner?.Creature?.GetPowerAmount<StrengthPower>() ?? 0;
		return Math.Max(0, BaseDamage + _usesThisTurn * DamageStepPerUse + strength * 2);
	}

	private void SyncVars()
	{
		if (DynamicVars.ContainsKey("Damage"))
		{
			DynamicVars.Damage.BaseValue = BaseDamage + _usesThisTurn * DamageStepPerUse;
		}
		InvokeDisplayAmountChanged();
	}

	public override Task BeforeCombatStart()
	{
		_isPlayerTurn = false;
		_usesThisTurn = 0;
		SyncVars();
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		_isPlayerTurn = side == CombatSide.Player;
		if (_isPlayerTurn)
		{
			_usesThisTurn = 0;
		}
		SyncVars();
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_isPlayerTurn = false;
		_usesThisTurn = 0;
		SyncVars();
		return Task.CompletedTask;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || Owner?.Creature == null)
		{
			return;
		}

		// Allow VoidRelic / ?Card temporary instances to trigger in combat seamlessly
		if (!Owner.Relics.Contains(this) && CombatManager.Instance.IsInProgress)
		{
			_isPlayerTurn = true;
		}

		if (!CanUseThisTurn)
		{
			return;
		}

		List<Creature> aliveEnemies = Owner.Creature.CombatState?.HittableEnemies
			.Where(e => e.IsAlive)
			.ToList() ?? [];
		if (aliveEnemies.Count == 0)
		{
			return;
		}

		int damage = ComputeCurrentDamage();
		_usesThisTurn++;
		SyncVars();

		Flash();
		await PlayerCmd.LoseGold(GoldCost, Owner);
		NGame.Instance?.ScreenShake(ShakeStrength.Strong, ShakeDuration.Short);
		RelicPresentationHelper.PlayPckSfxVariant(RelicPresentationHelper.RockCrumbleKeys, 0.5f);

		await CreatureCmd.Damage(
			playerChoiceContext,
			aliveEnemies,
			damage,
			ValueProp.Unblockable | ValueProp.Unpowered,
			Owner.Creature);

		if (aliveEnemies.Any(e => e.IsDead))
		{
			IsaacAttackVfx.PlayCoinShower(Owner.Creature, 3);
			await PlayerCmd.GainGold(KillGoldRefund, Owner);
		}
	}
}
