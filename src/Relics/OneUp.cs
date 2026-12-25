using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class OneUp : RelicModel
{
	private bool _wasUsed;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool IsUsedUp => _wasUsed;

	[SavedProperty]
	public bool WasUsed
	{
		get
		{
			return _wasUsed;
		}
		set
		{
			AssertMutable();
			_wasUsed = value;
			if (IsUsedUp)
			{
				base.Status = RelicStatus.Disabled;
			}
		}
	}

	public override bool ShouldDieLate(Creature creature)
	{
		return creature != base.Owner.Creature || _wasUsed;
	}

	public override Task AfterObtained()
	{
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.ONE_UP_THEREMIN, volume: 0.72f, pitch: 1.0f, dedupMs: 500);
		return Task.CompletedTask;
	}

	public override async Task AfterPreventingDeath(Creature creature)
	{
		Flash();
		WasUsed = true;
		AudioPlaybackService.Instance.PlaySound("res://BindingOfTheSpire/audio/sfx/1_up_theremin.wav", 0.7f);
		await CreatureCmd.Heal(creature, creature.MaxHp);

		RunState? runState = (base.Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}
		// In multiplayer, only rewind room if solo or no other teammates are still alive
		bool canRewindRoom = runState.Players.Count <= 1 || runState.Players.All((p) => p == base.Owner || p.Creature.IsDead);
		if (!canRewindRoom)
		{
			return;
		}
		List<MapCoord> visited = AccessTools.FieldRefAccess<RunState, List<MapCoord>>("_visitedMapCoords")(runState);
		if (visited.Count >= 2)
		{
			MapCoord prevCoord = visited[visited.Count - 2];
			TaskHelper.RunSafely(DeferredReturnToPreviousRoomAsync(runState, prevCoord));
		}
	}

	private static async Task DeferredReturnToPreviousRoomAsync(RunState runState, MapCoord prevCoord)
	{
		try
		{
			// Let the current CreatureCmd.Kill / damage call stack unwind cleanly before tearing down the room
			await Task.Delay(150);
			if (RunManager.Instance == null || RunManager.Instance.IsChangingRooms)
			{
				return;
			}
			List<MapCoord> visited = AccessTools.FieldRefAccess<RunState, List<MapCoord>>("_visitedMapCoords")(runState);
			if (visited.Count >= 2)
			{
				visited.RemoveAt(visited.Count - 1);
			}
			List<List<MapPointHistoryEntry>> history = AccessTools.FieldRefAccess<RunState, List<List<MapPointHistoryEntry>>>("_mapPointHistory")(runState);
			if (history != null && history.Count > 0)
			{
				List<MapPointHistoryEntry> currentActHistory = history[history.Count - 1];
				if (currentActHistory.Count >= 2)
				{
					currentActHistory.RemoveAt(currentActHistory.Count - 1);
				}
			}
			if (AccessTools.Method(typeof(RunManager), "EnterMapCoordInternal", new[] { typeof(MapCoord), typeof(AbstractRoom), typeof(bool) })
				?.Invoke(RunManager.Instance, new object?[] { prevCoord, null, true }) is Task enterTask)
			{
				await enterTask;
			}
		}
		catch (Exception ex)
		{
			Log.Warn("[IsaacPlugin] OneUp deferred room rewind failed: " + ex.Message);
		}
	}
}
