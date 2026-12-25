using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

/// <summary>
/// Vanishing Twin: After pickup, duplicates the first Boss encountered into two copies,
/// and doubles all rewards earned from defeating that Boss.
/// </summary>
public class VanishingTwin : RelicModel
{
	private bool _hasTriggeredBoss;
	private bool _pendingDoubleReward;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool IsUsedUp => _hasTriggeredBoss && !_pendingDoubleReward;

	[SavedProperty]
	public bool HasTriggeredBoss
	{
		get => _hasTriggeredBoss;
		set
		{
			AssertMutable();
			_hasTriggeredBoss = value;
			RefreshStatus();
		}
	}

	[SavedProperty]
	public bool PendingDoubleReward
	{
		get => _pendingDoubleReward;
		set
		{
			AssertMutable();
			_pendingDoubleReward = value;
			RefreshStatus();
		}
	}

	public void MarkConsumed()
	{
		AssertMutable();
		_hasTriggeredBoss = true;
		_pendingDoubleReward = false;
		RefreshStatus();
	}

	private void RefreshStatus()
	{
		if (_hasTriggeredBoss && !_pendingDoubleReward)
		{
			Status = RelicStatus.Disabled;
		}
		else if (_pendingDoubleReward)
		{
			Status = RelicStatus.Active;
		}
		else
		{
			Status = RelicStatus.Normal;
		}
	}

	public override Task AfterObtained()
	{
		RefreshStatus();
		return Task.CompletedTask;
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		// If somehow a previous boss fight didn't go through RewardsSet, clean up stale pending flag on non-boss rooms
		if (_hasTriggeredBoss && _pendingDoubleReward && room is not CombatRoom { RoomType: RoomType.Boss })
		{
			MarkConsumed();
		}
		RefreshStatus();
		return Task.CompletedTask;
	}

	public override async Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (_hasTriggeredBoss
			|| side != CombatSide.Player
			|| combatState == null
			|| combatState.RoundNumber != 1
			|| Owner?.RunState?.CurrentRoom is not CombatRoom { RoomType: RoomType.Boss })
		{
			return;
		}

		List<Creature> bosses = combatState.Enemies
			.Where(e => e != null && e.IsAlive && e.Monster != null && !e.HasPower<MinionPower>())
			.ToList();
		if (bosses.Count == 0)
		{
			return;
		}

		Creature primaryBoss = bosses[0];
		Type bossType = primaryBoss.Monster!.GetType();

		// Prevent duplicating again if another co-op player's Vanishing Twin already cloned this boss
		bool alreadyClonedInRoom = bosses.Count(b => b.Monster?.GetType() == bossType) >= 2;

		HasTriggeredBoss = true;
		PendingDoubleReward = true;
		Flash();

		if (alreadyClonedInRoom)
		{
			return;
		}

		try
		{
			Creature? clone = await SpawnBossCloneAsync(combatState, bossType);
			if (clone != null)
			{
				OffsetTwinBossPositions(primaryBoss, clone);
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.70f, 0.94f, 80);
				Vector2 cloneCenter = IsaacAttackVfx.GetCreatureCenter(clone, new Vector2(1080f, 520f));
				RelicPresentationHelper.PlayPoofSmallAtPosition(cloneCenter, new Color(0.75f, 0.55f, 0.95f, 0.92f), 2.4f);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[BindingOfTheSpire] VanishingTwin failed to duplicate boss {bossType.Name}: {ex.Message}");
		}
	}

	private static async Task<Creature?> SpawnBossCloneAsync(ICombatState combatState, Type monsterType)
	{
		MethodInfo? genericAdd = typeof(CreatureCmd)
			.GetMethods(BindingFlags.Public | BindingFlags.Static)
			.FirstOrDefault(m =>
				m.Name == nameof(CreatureCmd.Add)
				&& m.IsGenericMethodDefinition
				&& m.GetGenericArguments().Length == 1
				&& m.GetParameters().Length == 2
				&& m.GetParameters()[0].ParameterType.IsInstanceOfType(combatState)
				&& m.GetParameters()[1].ParameterType == typeof(string));

		if (genericAdd == null)
		{
			Log.Warn("[BindingOfTheSpire] VanishingTwin could not locate CreatureCmd.Add<T>(CombatState, string?)");
			return null;
		}

		MethodInfo bound = genericAdd.MakeGenericMethod(monsterType);
		object? result = bound.Invoke(null, new object?[] { combatState, null });
		if (result is Task<Creature> task)
		{
			return await task;
		}
		return null;
	}

	private static void OffsetTwinBossPositions(Creature original, Creature clone)
	{
		NCombatRoom? room = NCombatRoom.Instance;
		if (room == null)
		{
			return;
		}
		NCreature? origNode = room.GetCreatureNode(original);
		NCreature? cloneNode = room.GetCreatureNode(clone);
		if (origNode == null || cloneNode == null || !GodotObject.IsInstanceValid(origNode) || !GodotObject.IsInstanceValid(cloneNode))
		{
			return;
		}

		Vector2 basePos = origNode.GlobalPosition;
		// Nudge original slightly right and place twin cleanly to the left-back so hitboxes & intents never overlap
		origNode.GlobalPosition = basePos + new Vector2(95f, 18f);
		cloneNode.GlobalPosition = basePos + new Vector2(-205f, -24f);
	}
}
