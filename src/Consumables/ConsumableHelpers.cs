using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Gold;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Shared effect primitives for Isaac consumables across health, combat, economy, RNG, and map systems.
/// </summary>
public static class ConsumableHelpers
{
	private static readonly ConditionalWeakTable<EncounterModel, object> FledEncounters = new ConditionalWeakTable<EncounterModel, object>();

	private static readonly object FledMarker = new object();

	public static void MarkEncounterFled(EncounterModel? encounter)
	{
		if (encounter != null)
		{
			FledEncounters.AddOrUpdate(encounter, FledMarker);
		}
	}

	public static bool IsEncounterFled(EncounterModel? encounter)
	{
		return encounter != null && FledEncounters.TryGetValue(encounter, out _);
	}

	public static CombatRoom? GetCurrentCombatRoom(Player? player)
	{
		if (player == null)
		{
			return null;
		}
		IRunState? runState = player.RunState ?? RunManager.Instance?.DebugOnlyGetState();
		return runState?.CurrentRoom as CombatRoom;
	}

	public static bool IsBossCombat(Player? player)
	{
		CombatRoom? room = GetCurrentCombatRoom(player);
		return room != null && room.RoomType == RoomType.Boss;
	}

	public static List<Creature> GetAliveHittableEnemies(Creature? source)
	{
		ICombatState? combatState = source?.CombatState;
		if (combatState == null)
		{
			return new List<Creature>();
		}
		return combatState.HittableEnemies.Where((Creature c) => c.IsAlive).ToList();
	}

	public static Creature? GetHighestHpEnemy(Creature? source)
	{
		return GetAliveHittableEnemies(source)
			.OrderByDescending((Creature c) => c.CurrentHp)
			.ThenBy((Creature c) => c.Name)
			.FirstOrDefault();
	}
	public static async Task HealAsync(Creature target, decimal amount)
	{
		if (target == null || !target.IsAlive || amount <= 0m)
		{
			return;
		}
		await CreatureCmd.Heal(target, amount);
	}

	public static async Task<int> LoseHpNonLethalAsync(PlayerChoiceContext choiceContext, Creature target, int amount)
	{
		if (target == null || !target.IsAlive || amount <= 0)
		{
			return 0;
		}
		int maxSafeLoss = Math.Max(0, target.CurrentHp - 1);
		int actual = Math.Min(amount, maxSafeLoss);
		if (actual <= 0)
		{
			return 0;
		}
		await CreatureCmd.Damage(choiceContext, target, actual, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, target);
		return actual;
	}

	public static async Task GainMaxHpAsync(Creature target, decimal amount)
	{
		if (target == null || !target.IsAlive || amount <= 0m)
		{
			return;
		}
		await CreatureCmd.GainMaxHp(target, amount);
	}

	public static async Task GainSoulHeartAsync(Player player, int amount)
	{
		if (player == null || amount <= 0)
		{
			return;
		}
		await SoulShieldCommand.GainSoulHeart(player, amount);
	}

	public static async Task DamageSingleAsync(
		PlayerChoiceContext choiceContext,
		Creature source,
		Creature target,
		decimal amount,
		ValueProp props = ValueProp.Unpowered)
	{
		if (target == null || !target.IsAlive || amount <= 0m)
		{
			return;
		}
		await CreatureCmd.Damage(choiceContext, target, amount, props, source);
	}

	public static async Task DamageAllEnemiesAsync(
		PlayerChoiceContext choiceContext,
		Creature source,
		decimal amount,
		ValueProp props = ValueProp.Unpowered)
	{
		ICombatState? combatState = source?.CombatState;
		if (combatState == null || amount <= 0m)
		{
			return;
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature c) => c.IsAlive).ToList();
		if (enemies.Count == 0)
		{
			return;
		}
		await CreatureCmd.Damage(choiceContext, enemies, amount, props, source);
	}

	public static async Task GainBlockAsync(Creature target, decimal amount)
	{
		if (target == null || !target.IsAlive || amount <= 0m || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		await CreatureCmd.GainBlock(target, amount, ValueProp.Unpowered, null);
	}

	public static async Task ApplyPowerAsync<TPower>(
		PlayerChoiceContext choiceContext,
		Creature target,
		decimal amount,
		Creature? applier) where TPower : PowerModel
	{
		if (target == null || !target.IsAlive || amount <= 0m || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		await PowerCmd.Apply<TPower>(choiceContext, target, amount, applier, null);
	}

	public static async Task GainEnergyAsync(Player player, decimal amount)
	{
		if (player == null || amount <= 0m || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		await PlayerCmd.GainEnergy(amount, player);
	}

	public static async Task DrawCardsAsync(PlayerChoiceContext choiceContext, Player player, decimal count)
	{
		if (player == null || count <= 0m || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		await CardPileCmd.Draw(choiceContext, count, player);
	}

	public static async Task GainGoldAsync(Player player, decimal amount)
	{
		if (player == null || amount <= 0m)
		{
			return;
		}
		await PlayerCmd.GainGold(amount, player);
	}

	public static async Task<int> LoseGoldAsync(Player player, int amount)
	{
		if (player == null || amount <= 0 || player.Gold <= 0)
		{
			return 0;
		}
		int actual = Math.Min(amount, player.Gold);
		await PlayerCmd.LoseGold(actual, player, GoldLossType.Lost);
		return actual;
	}

	public static Rng GetDeterministicRng(Player player)
	{
		return CombatManager.Instance.IsInProgress
			? player.RunState.Rng.CombatPotionGeneration
			: player.PlayerRng.Rewards;
	}

	public static T? PickWeighted<T>(Rng rng, IReadOnlyList<T> items, Func<T, int> weightSelector)
	{
		if (items == null || items.Count == 0)
		{
			return default;
		}
		int totalWeight = 0;
		foreach (T item in items)
		{
			totalWeight += Math.Max(0, weightSelector(item));
		}
		if (totalWeight <= 0)
		{
			return rng.NextItem(items);
		}
		int roll = rng.NextInt(0, totalWeight);
		int cumulative = 0;
		foreach (T item in items)
		{
			cumulative += Math.Max(0, weightSelector(item));
			if (roll < cumulative)
			{
				return item;
			}
		}
		return items[items.Count - 1];
	}

	public static bool CanTeleportOnMap(Player? player)
	{
		if (player == null || CombatManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		RunState? runState = (player.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return false;
		}
		MapCoord? currentCoord = runState.CurrentMapCoord;
		return runState.Map.GetAllMapPoints().Any((MapPoint p) => currentCoord == null || p.coord != currentCoord.Value);
	}

	public static bool CanTeleportToNonBossNonAncientMapPoint(Player? player)
	{
		if (player == null || CombatManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		RunState? runState = (player.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return false;
		}
		MapCoord? currentCoord = runState.CurrentMapCoord;
		return runState.Map.GetAllMapPoints().Any((MapPoint p) =>
			p.PointType != MapPointType.Boss
			&& p.PointType != MapPointType.Ancient
			&& (currentCoord == null || p.coord != currentCoord.Value));
	}

	public static Task<bool> TryTeleportRandomRoomAsync(Player player)
	{
		if (!CanTeleportOnMap(player))
		{
			return Task.FromResult(false);
		}
		RunState? runState = (player.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return Task.FromResult(false);
		}
		MapCoord? currentCoord = runState.CurrentMapCoord;
		List<MapPoint> candidates = runState.Map.GetAllMapPoints()
			.Where((MapPoint p) => currentCoord == null || p.coord != currentCoord.Value)
			.ToList();
		if (candidates.Count == 0)
		{
			return Task.FromResult(false);
		}
		List<MapPoint> unvisited = candidates.Where((MapPoint p) => !runState.VisitedMapCoords.Contains(p.coord)).ToList();
		List<MapPoint> pool = unvisited.Count > 0 ? unvisited : candidates;
		MapPoint target = player.PlayerRng.Rewards.NextItem(pool);
		TaskHelper.RunSafely(DeferredTeleportAsync(runState, target.coord));
		return Task.FromResult(true);
	}

	public static Task TeleportToMapCoordAsync(RunState runState, MapCoord targetCoord, AbstractRoom? preFinishedRoom = null)
	{
		TaskHelper.RunSafely(DeferredTeleportAsync(runState, targetCoord, preFinishedRoom));
		return Task.CompletedTask;
	}

	private sealed class SubEventFrame
	{
		public List<EventModel>? SavedEvents;
		public EventModel? SavedCanonicalEvent;
		public uint SavedPageIndex;
		public List<uint?>? SavedPlayerVotes;
	}

	private static readonly Stack<SubEventFrame> SubEventStack = new Stack<SubEventFrame>();

	public static bool HasActiveSubEvent => SubEventStack.Count > 0;

	public static void ResetSubEventState()
	{
		SubEventStack.Clear();
	}

	public static bool CanEnterSubEvent(Player? owner)
	{
		if (owner?.RunState == null || RunManager.Instance == null || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		if (HasActiveSubEvent || owner.RunState.CurrentRoomCount > 1)
		{
			return false;
		}
		if (owner.RunState.CurrentRoom is CombatRoom cr && cr.RoomType == RoomType.Boss)
		{
			return false;
		}
		return true;
	}

	public static void ScheduleDeferredEnterEvent(EventModel canonicalEvent)
	{
		TaskHelper.RunSafely(DeferredEnterEventAsync(canonicalEvent));
	}

	private static void RestoreEventSynchronizerSnapshot(EventSynchronizer sync, SubEventFrame frame)
	{
		if (frame.SavedEvents == null || frame.SavedEvents.Count == 0)
		{
			return;
		}
		if (AccessTools.Field(typeof(EventSynchronizer), "_events")?.GetValue(sync) is List<EventModel> eventsList)
		{
			eventsList.Clear();
			eventsList.AddRange(frame.SavedEvents);
		}
		AccessTools.Field(typeof(EventSynchronizer), "_canonicalEvent")?.SetValue(sync, frame.SavedCanonicalEvent);
		AccessTools.Field(typeof(EventSynchronizer), "_pageIndex")?.SetValue(sync, frame.SavedPageIndex);
		if (frame.SavedPlayerVotes != null && AccessTools.Field(typeof(EventSynchronizer), "_playerVotes")?.GetValue(sync) is List<uint?> votesList)
		{
			votesList.Clear();
			votesList.AddRange(frame.SavedPlayerVotes);
		}
		FieldInfo? nodeBackingField = AccessTools.Field(typeof(EventModel), "<Node>k__BackingField");
		foreach (EventModel ev in frame.SavedEvents)
		{
			nodeBackingField?.SetValue(ev, null);
		}
	}

	private static async Task DeferredEnterEventAsync(EventModel canonicalEvent)
	{
		await Task.Delay(120);
		RunManager? runManager = RunManager.Instance;
		if (runManager == null || !runManager.IsInProgress || runManager.IsChangingRooms)
		{
			return;
		}
		SubEventFrame frame = new SubEventFrame();
		RunState? state = runManager.DebugOnlyGetState();
		if (state?.CurrentRoom is EventRoom)
		{
			EventSynchronizer sync = runManager.EventSynchronizer;
			if (AccessTools.Field(typeof(EventSynchronizer), "_events")?.GetValue(sync) is List<EventModel> eventsList)
			{
				frame.SavedEvents = new List<EventModel>(eventsList);
				// Clear before BeginEvent so BeginEvent does not call EnsureCleanup() on the paused parent event.
				eventsList.Clear();
			}
			frame.SavedCanonicalEvent = AccessTools.Field(typeof(EventSynchronizer), "_canonicalEvent")?.GetValue(sync) as EventModel;
			if (AccessTools.Field(typeof(EventSynchronizer), "_pageIndex")?.GetValue(sync) is uint pageIdx)
			{
				frame.SavedPageIndex = pageIdx;
			}
			if (AccessTools.Field(typeof(EventSynchronizer), "_playerVotes")?.GetValue(sync) is List<uint?> votesList)
			{
				frame.SavedPlayerVotes = new List<uint?>(votesList);
			}
		}
		SubEventStack.Push(frame);
		try
		{
			await runManager.EnterRoomWithoutExitingCurrentRoom(new EventRoom(canonicalEvent), fadeToBlack: true);
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin] DeferredEnterEventAsync failed for {canonicalEvent.Id.Entry}: {ex}");
			if (SubEventStack.Count > 0)
			{
				SubEventFrame popped = SubEventStack.Pop();
				RestoreEventSynchronizerSnapshot(runManager.EventSynchronizer, popped);
			}
			try
			{
				await runManager.FadeIn();
			}
			catch
			{
			}
		}
	}

	public static async Task ExitSubEventRoomAsync()
	{
		RunManager? runManager = RunManager.Instance;
		if (runManager == null)
		{
			return;
		}
		RunState? state = runManager.DebugOnlyGetState();
		if (state == null)
		{
			return;
		}
		SubEventFrame? frame = SubEventStack.Count > 0 ? SubEventStack.Pop() : null;
		AccessTools.Method(typeof(RunManager), "SetIsChangingRooms")?.Invoke(runManager, new object[] { true });
		try
		{
			await runManager.FadeOut();
			AbstractRoom? exitedRoom = null;
			if (AccessTools.Method(typeof(RunManager), "ExitCurrentRoom")?.Invoke(runManager, Array.Empty<object>()) is Task<AbstractRoom?> exitTask)
			{
				exitedRoom = await exitTask;
			}
			if (NRun.Instance?.EventRoom is NEventRoom oldEventRoom && GodotObject.IsInstanceValid(oldEventRoom))
			{
				oldEventRoom.GetParent()?.RemoveChild(oldEventRoom);
				oldEventRoom.QueueFree();
			}
			AccessTools.Method(typeof(RunManager), "ClearScreens")?.Invoke(runManager, Array.Empty<object>());
			AbstractRoom? prevRoom = state.CurrentRoomCount > 0 ? state.CurrentRoom : null;
			if (prevRoom is EventRoom)
			{
				if (frame?.SavedEvents != null && frame.SavedEvents.Count > 0)
				{
					RestoreEventSynchronizerSnapshot(runManager.EventSynchronizer, frame);
					if (exitedRoom != null)
					{
						await prevRoom.Resume(exitedRoom, state);
					}
					NRunMusicController.Instance?.UpdateTrack();
					ActiveScreenContext.Instance.Update();
					await runManager.FadeIn();
				}
				else
				{
					NRunMusicController.Instance?.UpdateTrack();
					await runManager.FadeIn();
					runManager.Proceed();
				}
			}
			else if (prevRoom is RestSiteRoom)
			{
				if (exitedRoom != null)
				{
					await prevRoom.Resume(exitedRoom, state);
				}
				NRunMusicController.Instance?.UpdateTrack();
				ActiveScreenContext.Instance.Update();
				await runManager.FadeIn();
			}
			else if (prevRoom is MerchantRoom)
			{
				if (state.GameMode == GameMode.Blitz)
				{
					BackgroundAssets bgAssets = state.Act.GenerateBackgroundAssets(NCombatRoom.GenerateBackgroundRngForCurrentPoint(state));
					NRun.Instance?.SetCurrentRoom(NBlitzMerchantRoom.Create(state.Players, bgAssets));
				}
				else
				{
					NRun.Instance?.SetCurrentRoom(NStandardMerchantRoom.Create(state.Players));
				}
				NRunMusicController.Instance?.UpdateTrack();
				ActiveScreenContext.Instance.Update();
				await runManager.FadeIn();
			}
			else if (prevRoom is TreasureRoom treasureRoom)
			{
				NRun.Instance?.SetCurrentRoom(NTreasureRoom.Create(treasureRoom, state));
				NRunMusicController.Instance?.UpdateTrack();
				ActiveScreenContext.Instance.Update();
				await runManager.FadeIn();
			}
			else
			{
				NRunMusicController.Instance?.UpdateTrack();
				await runManager.FadeIn();
				runManager.Proceed();
			}
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin] Failed to exit sub-event room: {ex}");
			try
			{
				await runManager.FadeIn();
			}
			catch
			{
			}
			runManager.Proceed();
		}
		finally
		{
			AccessTools.Method(typeof(RunManager), "SetIsChangingRooms")?.Invoke(runManager, new object[] { false });
		}
	}

	public static void ScheduleDeferredEnterAct(int targetActIndex)
	{
		TaskHelper.RunSafely(DeferredEnterActAsync(targetActIndex));
	}

	private static async Task DeferredEnterActAsync(int targetActIndex)
	{
		await Task.Delay(120);
		if (RunManager.Instance == null || !RunManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return;
		}
		await RunManager.Instance.EnterAct(targetActIndex);
	}

	private static async Task DeferredTeleportAsync(RunState runState, MapCoord targetCoord, AbstractRoom? preFinishedRoom = null)
	{
		await Task.Delay(120);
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
			?.Invoke(RunManager.Instance, new object?[] { targetCoord, preFinishedRoom, true }) is Task enterTask)
		{
			await enterTask;
		}
		else
		{
			Log.Warn("[IsaacPlugin] ConsumableHelpers.DeferredTeleportAsync could not invoke RunManager.EnterMapCoordInternal.");
		}
	}

	public static async Task<int> LoseHpExactAsync(PlayerChoiceContext choiceContext, Creature target, int amount)
	{
		if (target == null || !target.IsAlive || amount <= 0)
		{
			return 0;
		}
		await CreatureCmd.Damage(choiceContext, target, amount, ValueProp.Unblockable | ValueProp.Unpowered | ValueProp.Move, target);
		return amount;
	}

	public static async Task<bool> EscapeCurrentCombatAsync(Player player)
	{
		CombatRoom? room = GetCurrentCombatRoom(player);
		if (room == null || room.RoomType == RoomType.Boss || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		List<Creature> enemies = player.Creature.CombatState?.Enemies.Where((Creature e) => e != null && !e.IsDead).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return false;
		}
		MarkEncounterFled(room.Encounter);
		foreach (Creature enemy in enemies)
		{
			await CreatureCmd.Escape(enemy, removeCreatureNode: true);
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
		return true;
	}

	public static async Task<bool> EndCurrentCombatWithRewardsAsync(Player player)
	{
		CombatRoom? room = GetCurrentCombatRoom(player);
		if (room == null || room.RoomType == RoomType.Boss || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		List<Creature> enemies = player.Creature.CombatState?.Enemies.Where((Creature e) => e != null && e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return false;
		}
		await CreatureCmd.Kill(enemies, force: true);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
		return true;
	}

	public static async Task<int> GrantRandomColorlessEtherealCardsAsync(PlayerChoiceContext choiceContext, Player player, int count)
	{
		if (player == null || count <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return 0;
		}
		IEnumerable<CardModel> pool = ModelDb.CardPool<ColorlessCardPool>().GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint);
		Rng rng = GetDeterministicRng(player);
		List<CardModel> cards = CardFactory.GetForCombat(player, pool, count, rng).ToList();
		int added = 0;
		foreach (CardModel card in cards)
		{
			CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
			await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
			added++;
		}
		return added;
	}

	public static async Task<int> GrantRandomRareAttackAndSkillEtherealAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress)
		{
			return 0;
		}
		List<CardModel> unlocked = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.ToList();
		Rng rng = GetDeterministicRng(player);
		int added = 0;
		foreach (CardType targetType in new[] { CardType.Attack, CardType.Skill })
		{
			List<CardModel> rarePool = unlocked.Where((CardModel c) => c.Type == targetType && c.Rarity == CardRarity.Rare).ToList();
			List<CardModel> candidatePool = rarePool.Count > 0
				? rarePool
				: unlocked.Where((CardModel c) => c.Type == targetType).ToList();
			CardModel? card = CardFactory.GetForCombat(player, candidatePool, 1, rng).FirstOrDefault();
			if (card != null)
			{
				CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
				await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
				added++;
			}
		}
		return added;
	}

	public static async Task TriggerJusticeRandomResourceAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !player.Creature.IsAlive)
		{
			return;
		}
		int roll = GetDeterministicRng(player).NextInt(0, 4);
		switch (roll)
		{
		case 0:
			await GainGoldAsync(player, 25m);
			break;
		case 1:
			await GainEnergyAsync(player, 2m);
			break;
		case 2:
			await DrawCardsAsync(choiceContext, player, 2m);
			break;
		default:
			await GainBlockAsync(player.Creature, 15m);
			break;
		}
	}

	public static async Task ReshuffleAllPilesIntoDrawAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		List<CardModel> discardCards = PileType.Discard.GetPile(player).Cards.ToList();
		List<CardModel> exhaustCards = PileType.Exhaust.GetPile(player).Cards.ToList();
		List<CardModel> combined = new List<CardModel>(discardCards.Count + exhaustCards.Count);
		combined.AddRange(discardCards);
		combined.AddRange(exhaustCards);
		if (combined.Count > 0)
		{
			await CardPileCmd.Add(combined, PileType.Draw, CardPilePosition.Random);
		}
		await CardPileCmd.Shuffle(choiceContext, player);
	}

	public static async Task<bool> GrantRandomConsumableAsync(Player player)
	{
		if (player == null || !player.HasOpenPotionSlots)
		{
			return false;
		}
		Rng rng = GetDeterministicRng(player);
		bool hasStarterDeck = player.Relics != null && player.Relics.Any((RelicModel r) => r is BindingOfTheSpire.Relics.StarterDeck);
		bool hasLittleBaggy = player.Relics != null && player.Relics.Any((RelicModel r) => r is BindingOfTheSpire.Relics.LittleBaggy);
		ConsumableDefinition? def = ConsumableRegistry.RollWeighted(rng, filter: (ConsumableDefinition d) =>
		{
			if (d.IdEntry == "ISAAC_TAROT_JUDGEMENT_REVERSED")
			{
				return false;
			}
			if (hasStarterDeck && !hasLittleBaggy)
			{
				return d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Card;
			}
			if (hasLittleBaggy && !hasStarterDeck)
			{
				return d.Category == ConsumableCategory.Pill;
			}
			return true;
		});
		if (def == null)
		{
			def = ConsumableRegistry.RollWeighted(rng, filter: (ConsumableDefinition d) => d.IdEntry != "ISAAC_TAROT_JUDGEMENT_REVERSED");
		}
		if (def == null)
		{
			return false;
		}
		PotionModel canonical = ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType));
		if (canonical.ToMutable() is not IsaacConsumable consumable)
		{
			return false;
		}
		PotionProcureResult result = await ConsumableManager.TryGrantConsumableAsync(player, consumable);
		return result.success;
	}

	private static int _mimicDepth;

	public static bool IsInsideMimic => _mimicDepth > 0;

	private static int _activeReplayDepth;

	public static bool IsInsideActiveReplay => _activeReplayDepth > 0;

	public static bool IsEliteOrBossCombat(Player? player)
	{
		CombatRoom? room = GetCurrentCombatRoom(player);
		return room != null && (room.RoomType == RoomType.Boss || room.RoomType == RoomType.Elite);
	}

	public static async Task ApplyTemporaryStatsAsync(
		PlayerChoiceContext choiceContext,
		Creature target,
		int turns,
		int strength,
		int dexterity)
	{
		if (target == null || !target.IsAlive || turns <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		if (strength != 0)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, target, strength, target, null);
		}
		if (dexterity != 0)
		{
			await PowerCmd.Apply<DexterityPower>(choiceContext, target, dexterity, target, null);
		}
		PillTempStatTrackerPower? tracker = await PowerCmd.Apply<PillTempStatTrackerPower>(choiceContext, target, turns, target, null);
		if (tracker != null)
		{
			tracker.RegisterGrant(turns, strength, dexterity);
			int maxTurns = tracker.MaxTurnsLeft;
			if (maxTurns > 0 && tracker.Amount != maxTurns)
			{
				await PowerCmd.ModifyAmount(choiceContext, tracker, maxTurns - tracker.Amount, target, null, silent: true);
			}
		}
	}

	public static async Task<int> DamageRandomEnemyMultiHitAsync(
		PlayerChoiceContext choiceContext,
		Player player,
		int hits,
		decimal damagePerHit,
		ValueProp props,
		Color? vfxColor = null)
	{
		if (player == null || hits <= 0 || damagePerHit <= 0m || !CombatManager.Instance.IsInProgress)
		{
			return 0;
		}
		Rng rng = GetDeterministicRng(player);
		int executed = 0;
		for (int i = 0; i < hits; i++)
		{
			List<Creature> alive = GetAliveHittableEnemies(player.Creature);
			if (alive.Count == 0)
			{
				break;
			}
			Creature victim = rng.NextItem(alive);
			if (vfxColor.HasValue)
			{
				NCombatRoom.Instance?.PlaySplashVfx(victim, vfxColor.Value);
			}
			await DamageSingleAsync(choiceContext, player.Creature, victim, damagePerHit, props);
			executed++;
		}
		return executed;
	}

	public static async Task<bool> ExhaustRandomHandCardAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		List<CardModel> hand = PileType.Hand.GetPile(player).Cards.ToList();
		if (hand.Count == 0)
		{
			return false;
		}
		CardModel chosen = GetDeterministicRng(player).NextItem(hand);
		await CardCmd.Exhaust(choiceContext, chosen);
		return true;
	}

	public static async Task<bool> TransformRandomHandCardSameRarityAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress || player.Creature.CombatState == null)
		{
			return false;
		}
		List<CardModel> hand = PileType.Hand.GetPile(player).Cards.ToList();
		if (hand.Count == 0)
		{
			return false;
		}
		List<CardModel> transformableHand = hand.Where((CardModel c) => c.IsTransformable).ToList();
		if (transformableHand.Count == 0)
		{
			return false;
		}
		List<CardModel> standardHand = transformableHand
			.Where((CardModel c) => c.Rarity == CardRarity.Basic || c.Rarity == CardRarity.Common || c.Rarity == CardRarity.Uncommon || c.Rarity == CardRarity.Rare)
			.ToList();
		Rng rng = GetDeterministicRng(player);
		CardModel original = rng.NextItem(standardHand.Count > 0 ? standardHand : transformableHand);

		CardRarity targetRarity = original.Rarity switch
		{
			CardRarity.Basic => CardRarity.Common,
			CardRarity.Common => CardRarity.Common,
			CardRarity.Uncommon => CardRarity.Uncommon,
			CardRarity.Rare => CardRarity.Rare,
			_ => CardRarity.Common
		};

		List<CardModel> charPool = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.Where((CardModel c) => c.Rarity == targetRarity && c.Id != original.Id)
			.ToList();
		if (charPool.Count == 0)
		{
			charPool = ModelDb.AllCards
				.Where((CardModel c) => c.Rarity == targetRarity && c.Id != original.Id)
				.ToList();
		}
		if (charPool.Count == 0)
		{
			return false;
		}

		CardModel replacement = rng.NextItem(charPool).ToMutable();
		player.Creature.CombatState.AddCard(replacement, player);
		if (original.CurrentUpgradeLevel > 0)
		{
			CardCmd.Upgrade(replacement);
		}
		await CardCmd.Transform(original, replacement);
		return true;
	}

	public static async Task<int> TransformAllHandCardsSameRarityAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress || player.Creature.CombatState == null)
		{
			return 0;
		}
		List<CardModel> hand = PileType.Hand.GetPile(player).Cards.ToList();
		if (hand.Count == 0)
		{
			return 0;
		}
		List<CardModel> targets = hand
			.Where((CardModel c) => c.IsTransformable
				&& (c.Rarity == CardRarity.Basic || c.Rarity == CardRarity.Common || c.Rarity == CardRarity.Uncommon || c.Rarity == CardRarity.Rare))
			.ToList();
		if (targets.Count == 0)
		{
			return 0;
		}
		Rng rng = GetDeterministicRng(player);
		List<CardModel> unlocked = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.ToList();
		int count = 0;
		foreach (CardModel original in targets)
		{
			CardRarity targetRarity = original.Rarity switch
			{
				CardRarity.Basic => CardRarity.Common,
				CardRarity.Common => CardRarity.Common,
				CardRarity.Uncommon => CardRarity.Uncommon,
				CardRarity.Rare => CardRarity.Rare,
				_ => CardRarity.Common
			};
			List<CardModel> charPool = unlocked
				.Where((CardModel c) => c.Rarity == targetRarity && c.Id != original.Id)
				.ToList();
			if (charPool.Count == 0)
			{
				charPool = ModelDb.AllCards
					.Where((CardModel c) => c.Rarity == targetRarity && c.Id != original.Id)
					.ToList();
			}
			if (charPool.Count == 0)
			{
				continue;
			}
			CardModel replacement = rng.NextItem(charPool).ToMutable();
			player.Creature.CombatState.AddCard(replacement, player);
			if (original.CurrentUpgradeLevel > 0)
			{
				CardCmd.Upgrade(replacement);
			}
			await CardCmd.Transform(original, replacement);
			count++;
		}
		return count;
	}

	public static async Task<int> AddTempEtherealCommonCardsToDrawAsync(PlayerChoiceContext choiceContext, Player player, int count)
	{
		if (player == null || count <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return 0;
		}
		List<CardModel> unlocked = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.ToList();
		List<CardModel> pool = unlocked
			.Where((CardModel c) => c.Rarity == CardRarity.Common && c.Type != CardType.Curse && c.Type != CardType.Status)
			.ToList();
		if (pool.Count == 0)
		{
			pool = ModelDb.AllCards
				.Where((CardModel c) => c.Rarity == CardRarity.Common && c.Type != CardType.Curse && c.Type != CardType.Status)
				.ToList();
		}
		if (pool.Count == 0)
		{
			return 0;
		}
		Rng rng = GetDeterministicRng(player);
		List<CardModel> generated = CardFactory.GetForCombat(player, pool, count, rng).ToList();
		foreach (CardModel card in generated)
		{
			CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
			await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Draw, player, CardPilePosition.Random);
		}
		if (generated.Count > 0)
		{
			await CardPileCmd.Shuffle(choiceContext, player);
		}
		return generated.Count;
	}

	public static async Task<int> AddTempFreeCommonAttacksAsync(PlayerChoiceContext choiceContext, Player player, int count)
	{
		if (player == null || count <= 0 || !CombatManager.Instance.IsInProgress)
		{
			return 0;
		}
		List<CardModel> unlocked = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.ToList();
		List<CardModel> commonAttacks = unlocked
			.Where((CardModel c) => c.Type == CardType.Attack && c.Rarity == CardRarity.Common)
			.ToList();
		if (commonAttacks.Count == 0)
		{
			commonAttacks = unlocked.Where((CardModel c) => c.Type == CardType.Attack).ToList();
		}
		if (commonAttacks.Count == 0)
		{
			return 0;
		}
		Rng rng = GetDeterministicRng(player);
		int added = 0;
		for (int i = 0; i < count; i++)
		{
			CardModel? card = CardFactory.GetForCombat(player, commonAttacks, 1, rng).FirstOrDefault();
			if (card == null)
			{
				continue;
			}
			CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
			CardCmd.ApplyKeyword(card, CardKeyword.Exhaust);
			card.EnergyCost.SetThisTurn(0);
			await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
			added++;
		}
		return added;
	}

	public static async Task<bool> AddTempRareCardAsync(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		List<CardModel> unlocked = player.Character.CardPool
			.GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
			.ToList();
		List<CardModel> rarePool = unlocked.Where((CardModel c) => c.Rarity == CardRarity.Rare).ToList();
		List<CardModel> pool = rarePool.Count > 0 ? rarePool : unlocked;
		if (pool.Count == 0)
		{
			return false;
		}
		CardModel? card = CardFactory.GetForCombat(player, pool, 1, GetDeterministicRng(player)).FirstOrDefault();
		if (card == null)
		{
			return false;
		}
		CardCmd.ApplyKeyword(card, CardKeyword.Ethereal);
		CardCmd.ApplyKeyword(card, CardKeyword.Exhaust);
		await CardPileCmd.AddGeneratedCardToCombat(card, PileType.Hand, player);
		return true;
	}

	public static List<MapPoint> GetEhwazSkipTargets(Player? player)
	{
		if (player == null || CombatManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return new List<MapPoint>();
		}
		RunState? runState = (player.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return new List<MapPoint>();
		}
		MapPoint? current = runState.CurrentMapPoint ?? runState.Map.StartingMapPoint;
		if (current?.Children == null || current.Children.Count == 0)
		{
			return new List<MapPoint>();
		}
		List<MapPoint> grandChildren = current.Children
			.Where((MapPoint c) => c.Children != null)
			.SelectMany((MapPoint c) => c.Children)
			.Distinct()
			.OrderBy((MapPoint p) => p.coord.row)
			.ThenBy((MapPoint p) => p.coord.col)
			.ToList();
		if (grandChildren.Count > 0)
		{
			return grandChildren;
		}
		return current.Children
			.Distinct()
			.OrderBy((MapPoint p) => p.coord.row)
			.ThenBy((MapPoint p) => p.coord.col)
			.ToList();
	}

	public static bool CanSkipMapNodeForward(Player? player)
	{
		return GetEhwazSkipTargets(player).Count > 0;
	}

	public static Task<bool> TrySkipMapNodeForwardAsync(Player player)
	{
		List<MapPoint> targets = GetEhwazSkipTargets(player);
		if (targets.Count == 0)
		{
			return Task.FromResult(false);
		}
		MapPoint chosen = GetDeterministicRng(player).NextItem(targets);
		NetGameType netType = RunManager.Instance.NetService.Type;
		if (netType == NetGameType.Host || netType == NetGameType.Singleplayer)
		{
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new MoveToMapCoordAction(player, chosen.coord));
		}
		Log.Info($"[IsaacPlugin] Ehwaz skipping forward to valid map coord ({chosen.coord.col}, {chosen.coord.row}).");
		return Task.FromResult(true);
	}

	public static List<IsaacConsumable> GetClonableConsumablesInSlots(Player? player, IsaacConsumable? self)
	{
		List<IsaacConsumable> list = new List<IsaacConsumable>();
		if (player?.PotionSlots == null)
		{
			return list;
		}
		foreach (PotionModel? slot in player.PotionSlots)
		{
			if (slot is IsaacConsumable c
				&& !ReferenceEquals(c, self)
				&& c.Id.Entry != "ISAAC_RUNE_JERA")
			{
				list.Add(c);
			}
		}
		return list;
	}

	public static async Task<bool> TryExecuteMimicConsumableAsync(
		PlayerChoiceContext choiceContext,
		Player player,
		Creature? target,
		ConsumableDefinition def,
		bool playVoiceover = true)
	{
		if (player == null || def == null || _mimicDepth >= 1)
		{
			return false;
		}
		PotionModel canonical = ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType));
		if (canonical.ToMutable() is not IsaacConsumable mimic || mimic.ExcludeFromRandomMimic)
		{
			return false;
		}
		mimic.Owner = player;
		if (!mimic.CanMimicExecuteInCurrentState())
		{
			return false;
		}
		_mimicDepth++;
		try
		{
			bool ok = await mimic.ExecuteMimicAsync(choiceContext, target);
			if (ok && playVoiceover)
			{
				ConsumableManager.PlayConsumableVoiceoverOnly(mimic);
			}
			return ok;
		}
		finally
		{
			_mimicDepth--;
		}
	}

	public static bool CanReplayActiveRelicInCurrentState(Player? player, string? relicIdEntry)
	{
		if (player == null || string.IsNullOrEmpty(relicIdEntry) || _activeReplayDepth >= 1)
		{
			return false;
		}
		RelicModel? canonical = ModelDb.AllRelics.FirstOrDefault((RelicModel r) => r.Id.Entry == relicIdEntry);
		if (canonical is not IClickableRelic clickable)
		{
			return false;
		}
		bool inCombat = CombatManager.Instance.IsInProgress;
		if (canonical is D6)
		{
			return !inCombat && RelicRerollHelper.CanRerollCurrentContext(player);
		}
		if (clickable.GameActionType == GameActionType.CombatPlayPhaseOnly || clickable.GameActionType == GameActionType.Combat)
		{
			if (!inCombat)
			{
				return false;
			}
			if (clickable.TargetType == TargetType.AnyEnemy && GetAliveHittableEnemies(player.Creature).Count == 0)
			{
				return false;
			}
		}
		else if (clickable.GameActionType == GameActionType.NonCombat && inCombat)
		{
			return false;
		}
		if (canonical is GoldenRazor)
		{
			int razorCost = player.Relics.OfType<GoldenRazor>().FirstOrDefault()?.GetCurrentCost() ?? GoldenRazor.BaseGoldCost;
			if (player.Gold < razorCost)
			{
				return false;
			}
		}
		if (canonical is MagicFingers && player.Gold < MagicFingers.GoldCost)
		{
			return false;
		}
		if (canonical is GuppysPaw && player.Creature.MaxHp <= GuppysPaw.MaxHpSacrifice)
		{
			return false;
		}
		if (canonical is BloodDonationBag && (!inCombat || player.Creature.CurrentHp <= 3))
		{
			return false;
		}
		if (canonical is BlankCard)
		{
			bool hasConsumableCard = player.Potions.OfType<IsaacConsumable>().Any(c =>
				(c.Category == ConsumableCategory.Tarot || c.Category == ConsumableCategory.Card)
				&& !c.ExcludeFromRandomMimic
				&& c.Id.Entry != "ISAAC_CARD_QUESTION"
				&& c.Id.Entry != "ISAAC_CARD_WILD");
			if (!hasConsumableCard && (!inCombat || !PileType.Hand.GetPile(player).Cards.Any()))
			{
				return false;
			}
		}
		if (canonical is CrookedPenny && !RelicRerollHelper.CanRerollCurrentContext(player))
		{
			return false;
		}
		return true;
	}

	public static async Task<bool> TryReplayActiveRelicAsync(PlayerChoiceContext choiceContext, Player player, Creature? target, string? relicIdEntry)
	{
		if (!CanReplayActiveRelicInCurrentState(player, relicIdEntry) || string.IsNullOrEmpty(relicIdEntry))
		{
			return false;
		}
		RelicModel? canonical = ModelDb.AllRelics.FirstOrDefault((RelicModel r) => r.Id.Entry == relicIdEntry);
		if (canonical == null)
		{
			return false;
		}
		if (canonical is D6)
		{
			return RelicRerollHelper.ExecuteCurrentContext(player, "?Card");
		}
		Eraser? ownedEraser = canonical is Eraser
			? player.Relics.OfType<Eraser>().FirstOrDefault()
			: null;
		RelicModel? targetRelic = ownedEraser ?? canonical.ToMutable();
		if (targetRelic is not IClickableRelic clickable)
		{
			return false;
		}

		bool usingOwnedEraser = ownedEraser != null;
		int savedOwnedEraserCharge = ownedEraser != null ? ownedEraser.CurrentCharge : 0;

		_activeReplayDepth++;
		try
		{
			if (!usingOwnedEraser)
			{
				AccessTools.PropertySetter(typeof(RelicModel), nameof(RelicModel.Owner))?.Invoke(targetRelic, new object[] { player });
				FieldInfo? roomField = AccessTools.Field(targetRelic.GetType(), "_currentRoom");
				roomField?.SetValue(targetRelic, player.RunState?.CurrentRoom);
			}

			if (targetRelic is IChargeableRelic chargeable && targetRelic.DynamicVars.ContainsKey("Charge"))
			{
				int req = (int)Math.Ceiling(targetRelic.DynamicVars["Charge"].BaseValue);
				FieldInfo? chargeField = AccessTools.Field(typeof(IChargeableRelic), "_currentCharge");
				chargeField?.SetValue(chargeable, Math.Max(req, 1));
			}

			if (!usingOwnedEraser)
			{
				if (targetRelic is GoldenRazor goldenRazor)
				{
					goldenRazor.PrepareForExternalTrigger();
				}
				else if (targetRelic is MagicFingers magicFingers)
				{
					magicFingers.PrepareForExternalTrigger();
				}
				else if (targetRelic is AlabasterBox)
				{
					targetRelic.Status = RelicStatus.Active;
				}
			}

			InputEventMouseButton syntheticClick = new InputEventMouseButton
			{
				ButtonIndex = clickable.MouseButton,
				Pressed = true
			};
			PlayerChoiceContext ctxToUse = choiceContext;
			if (clickable.TargetType == TargetType.AnyEnemy)
			{
				List<Creature> alive = GetAliveHittableEnemies(player.Creature);
				if (alive.Count == 0)
				{
					return false;
				}
				Creature chosen = (target != null && target.IsAlive && target.IsEnemy)
					? target
					: GetDeterministicRng(player).NextItem(alive);
				ActivateRelicCmdAction syntheticAction = new ActivateRelicCmdAction(targetRelic, clickable.GameActionType, syntheticClick, chosen);
				ctxToUse = new GameActionPlayerChoiceContext(syntheticAction);
			}

			await clickable.OnRightClick(ctxToUse, syntheticClick);
			return true;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Active relic replay failed for {relicIdEntry}: {ex.Message}");
			return false;
		}
		finally
		{
			if (ownedEraser != null)
			{
				FieldInfo? chargeField = AccessTools.Field(typeof(IChargeableRelic), "_currentCharge");
				chargeField?.SetValue(ownedEraser, savedOwnedEraserCharge);
				AccessTools.Method(typeof(RelicModel), "InvokeDisplayAmountChanged")?.Invoke(ownedEraser, Array.Empty<object>());
			}
			_activeReplayDepth--;
		}
	}
}
