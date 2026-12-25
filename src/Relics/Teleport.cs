using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;

namespace BindingOfTheSpire.Relics;

public class Teleport : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => (decimal)_currentCharge >= base.DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new RelicChargeVar(2m) };

	[SavedProperty]
	public override int CurrentCharge
	{
		get
		{
			return _currentCharge;
		}
		set
		{
			AssertMutable();
			Log.Info("Saved charge: " + value);
			_currentCharge = (int)Math.Min(value, base.DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	private bool _isTeleporting;

	public Teleport()
	{
		_currentCharge = 2;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || _isTeleporting || (decimal)_currentCharge < base.DynamicVars["Charge"].BaseValue)
		{
			return Task.CompletedTask;
		}
		if (RunManager.Instance.IsChangingRooms)
		{
			return Task.CompletedTask;
		}
		RunState? runState = (base.Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return Task.CompletedTask;
		}
		MapCoord? currentCoord = runState.CurrentMapCoord;
		List<MapPoint> candidates = runState.Map.GetAllMapPoints()
			.Where((MapPoint p) => currentCoord == null || p.coord != currentCoord.Value)
			.ToList();
		if (candidates.Count == 0)
		{
			return Task.CompletedTask;
		}
		List<MapPoint> unvisited = candidates.Where((MapPoint p) => !runState.VisitedMapCoords.Contains(p.coord)).ToList();
		List<MapPoint> pool = unvisited.Count > 0 ? unvisited : candidates;
		MapPoint target = base.Owner.PlayerRng.Rewards.NextItem(pool);
		_isTeleporting = true;
		ConsumeCharge();
		Flash();
		RelicPresentationHelper.MarkPendingTeleportIn();
		TaskHelper.RunSafely(DeferredTeleportAsync(runState, target.coord, base.Owner?.Creature, () => _isTeleporting = false));
		return Task.CompletedTask;
	}

	private static async Task DeferredTeleportAsync(RunState runState, MapCoord targetCoord, Creature? ownerCreature, Action onDone)
	{
		try
		{
			await RelicPresentationHelper.PlayTeleportOutAsync(ownerCreature, playSfx: true, restoreVisualsAtEnd: false);
			if (!RunManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
			{
				return;
			}
			if (runState.VisitedMapCoords.Contains(targetCoord))
			{
				List<MapCoord>? visitedList = AccessTools.FieldRefAccess<RunState, List<MapCoord>>(runState, "_visitedMapCoords");
				visitedList?.Remove(targetCoord);
			}
			runState.AddVisitedMapCoord(targetCoord);
			if (AccessTools.Method(typeof(RunManager), "EnterMapCoordInternal", new[] { typeof(MapCoord), typeof(AbstractRoom), typeof(bool) })
				?.Invoke(RunManager.Instance, new object?[] { targetCoord, null, true }) is Task enterTask)
			{
				await enterTask;
			}
		}
		finally
		{
			onDone();
		}
	}
}
