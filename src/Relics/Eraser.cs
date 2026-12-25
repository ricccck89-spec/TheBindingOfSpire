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
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Vfx;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Eraser : IChargeableRelic, IClickableRelic
{
	private readonly HashSet<Creature> _markedThisTurn = [];
	private List<string> _erasedEnemyIds = [];
	private string _killedEnemiesSave = string.Empty;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AnyEnemy;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(1m),
		new DamageVar(18m, ValueProp.Unpowered | ValueProp.Unblockable),
		new DamageVar("BossDamage", 25m, ValueProp.Unpowered | ValueProp.Unblockable),
		new PowerVar<VulnerablePower>(2m),
		new IntVar("SoulHeart", 2m),
		new PowerVar<StrengthPower>(1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<StrengthPower>()
	];

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public string KilledEnemiesSave
	{
		get => _killedEnemiesSave;
		set
		{
			AssertMutable();
			Log.Info($"Saved killed enemies: {value}");
			_killedEnemiesSave = value ?? string.Empty;
			_erasedEnemyIds = _killedEnemiesSave
				.Split(';', StringSplitOptions.RemoveEmptyEntries)
				.Distinct(StringComparer.Ordinal)
				.ToList();
		}
	}

	public Eraser()
	{
		_currentCharge = 1;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		GameActionPlayerChoiceContext actionContext = (GameActionPlayerChoiceContext)playerChoiceContext;
		ActivateRelicCmdAction clickAction = (ActivateRelicCmdAction)actionContext.Action;
		Creature? target = clickAction.TargetCreature;
		if (target == null || !target.IsMonster || !target.IsAlive)
		{
			return;
		}

		ConsumeCharge();

		NCombatRoom? combatRoom = NCombatRoom.Instance;
		NCreature? playerNode = combatRoom?.GetCreatureNode(Owner.Creature);
		NCreature? targetNode = combatRoom?.GetCreatureNode(target);
		if (combatRoom?.CombatVfxContainer != null && playerNode != null && targetNode != null)
		{
			combatRoom.CombatVfxContainer.AddChildSafely(
				NItemThrowVfx.Create(playerNode.VfxSpawnPosition, targetNode.GetBottomOfHitbox(), Icon));
		}

		await Cmd.Wait(0.5f);

		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_ERASER_HIT, 0.75f);
		if (combatRoom?.CombatVfxContainer != null && target.IsAlive)
		{
			combatRoom.CombatVfxContainer.AddChildSafely(NGoopyImpactVfx.Create(target));
		}

		if (!target.IsAlive)
		{
			return;
		}

		_markedThisTurn.Add(target);

		bool isBossEncounter = Owner.Creature.CombatState?.Encounter?.RoomType == RoomType.Boss;
		if (isBossEncounter)
		{
			DamageVar bossDamage = (DamageVar)DynamicVars["BossDamage"];
			await CreatureCmd.Damage(
				playerChoiceContext,
				target,
				bossDamage.BaseValue,
				bossDamage.Props,
				Owner.Creature,
				null,
				null);

			if (target.IsAlive)
			{
				await PowerCmd.Apply<VulnerablePower>(
					playerChoiceContext,
					target,
					DynamicVars["VulnerablePower"].BaseValue,
					Owner.Creature,
					null);
			}
		}
		else
		{
			await CreatureCmd.Damage(
				playerChoiceContext,
				target,
				DynamicVars.Damage.BaseValue,
				DynamicVars.Damage.Props,
				Owner.Creature,
				null,
				null);

			if (target.IsAlive && target.MaxHp > 0 && target.CurrentHp * 4 <= target.MaxHp)
			{
				await CreatureCmd.Kill(target, force: true);
			}
		}

		if (target.IsDead)
		{
			await EraseMatchingEnemiesAsync(playerChoiceContext);
		}
	}

	public override Task AfterDeath(
		PlayerChoiceContext choiceContext,
		Creature target,
		CardModel? cardSource,
		bool wasRemovalPrevented,
		float deathAnimLength)
	{
		if (wasRemovalPrevented || target.Side == Owner.Creature.Side || !_markedThisTurn.Remove(target))
		{
			return Task.CompletedTask;
		}

		string modelId = target.ModelId.ToString();
		if (!_erasedEnemyIds.Contains(modelId))
		{
			Flash();
			_erasedEnemyIds.Add(modelId);
			_killedEnemiesSave = _killedEnemiesSave.Length > 0
				? $"{_killedEnemiesSave};{modelId}"
				: modelId;
		}

		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		_markedThisTurn.Clear();
		await EraseMatchingEnemiesAsync(new BlockingPlayerChoiceContext());
	}

	private async Task EraseMatchingEnemiesAsync(PlayerChoiceContext choiceContext)
	{
		ICombatState? combatState = Owner?.Creature?.CombatState;
		if (combatState == null || _erasedEnemyIds.Count == 0)
		{
			return;
		}

		int erasedCount = 0;
		List<Creature> enemies = combatState.Enemies.Where(e => e.IsAlive).ToList();
		foreach (Creature enemy in enemies)
		{
			if (_erasedEnemyIds.Contains(enemy.ModelId.ToString()))
			{
				erasedCount++;
				await CreatureCmd.Kill(enemy, force: true);
			}
		}

		if (erasedCount > 0 && Owner != null && Owner.Creature.IsAlive)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_ERASER_HIT, 0.65f);
			await SoulShieldCommand.GainSoulHeart(Owner, erasedCount * DynamicVars["SoulHeart"].IntValue);
			await PowerCmd.Apply<StrengthPower>(
				choiceContext,
				Owner.Creature,
				erasedCount * DynamicVars["StrengthPower"].BaseValue,
				Owner.Creature,
				null);
		}
	}

	public override Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Player)
		{
			_markedThisTurn.Clear();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_markedThisTurn.Clear();
		return Task.CompletedTask;
	}

	public override Task AfterActEntered()
	{
		IncreaseCharge(1);
		return Task.CompletedTask;
	}
}
