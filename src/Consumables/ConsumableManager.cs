using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables.Pills;
using BindingOfTheSpire.Consumables.Tarot;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Utils;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Odds;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Manages consumable lifecycle, slot runtime persistence, and cross-combat / per-run effects.
/// </summary>
public static class ConsumableManager
{
	private const float TarotUseSoundVolume = 0.75f;

	private const float TarotVoiceoverVolume = 0.5f;

	private static readonly ConditionalWeakTable<GameAction, HashSet<IsaacConsumable>> PlayedUseSoundByAction =
		new ConditionalWeakTable<GameAction, HashSet<IsaacConsumable>>();

	private static readonly HashSet<string> ExcludedActiveRelicIds = new HashSet<string>(StringComparer.Ordinal)
	{
		"VOID_RELIC",
		"R_KEY"
	};

	private static bool _initialized;

	private static bool _lastRoomWasMerchant;

	public static void Initialize()
	{
		if (_initialized)
		{
			return;
		}
		_initialized = true;
		try
		{
			EmbeddedAssetHelper.LoadWav(AudioClipIds.TAROT_CARD_USE);
			EmbeddedAssetHelper.LoadWav(AudioClipIds.SOUL_STONE_USE);
			EmbeddedAssetHelper.LoadWav(AudioClipIds.PILL_THUMBS_UP);
			EmbeddedAssetHelper.LoadWav(AudioClipIds.PILL_THUMBS_DOWN);
			EmbeddedAssetHelper.LoadWav(AudioClipIds.PILL_THUMBS_UP_AMPLIFIED);
			EmbeddedAssetHelper.LoadWav(AudioClipIds.PILL_THUMBS_DOWN_AMPLIFIED);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Preloading consumable use sounds failed: {ex.Message}");
		}
		Log.Info("[IsaacPlugin] ConsumableManager initialized.");
	}

	/// <summary>
	/// Unified client-side presentation callback invoked when an <see cref="IsaacConsumable"/>
	/// finishes executing successfully. Because STS2 synchronizes <see cref="UsePotionAction"/>
	/// across all peers via ActionQueueSynchronizer, every client receives this callback once
	/// per successful use without needing extra network broadcasts.
	/// </summary>
	public static void OnConsumableUsedSuccessfully(IsaacConsumable consumable, PlayerChoiceContext? choiceContext = null)
	{
		if (consumable == null || consumable.Category == ConsumableCategory.Pill)
		{
			return;
		}

		if (consumable.Owner != null && !consumable.ExcludeFromRandomMimic && !ConsumableHelpers.IsInsideMimic && !ConsumableHelpers.IsInsideActiveReplay)
		{
			ConsumablePlayerSaveData pData = GetOrCreatePlayerSaveData(consumable.Owner.NetId);
			pData.LastUsedConsumableId = consumable.Id.Entry;
			pData.LastUsedActionKind = 1;
			BindingOfTheSpire.Relics.EchoChamber.NotifyConsumableUsed(consumable, choiceContext);
		}

		if (consumable.UseSoundPlayedThisUse)
		{
			return;
		}

		GameAction? action = consumable.CurrentUseAction
			?? (choiceContext as GameActionPlayerChoiceContext)?.Action;
		if (action != null)
		{
			HashSet<IsaacConsumable> playedForAction = PlayedUseSoundByAction.GetOrCreateValue(action);
			lock (playedForAction)
			{
				if (!playedForAction.Add(consumable))
				{
					return;
				}
			}
		}

		consumable.UseSoundPlayedThisUse = true;
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		if (consumable.Category == ConsumableCategory.Tarot)
		{
			try
			{
				EmbeddedAssetHelper.PlayEmbeddedWav(AudioClipIds.TAROT_CARD_USE, linearVolume: TarotUseSoundVolume, pitchScale: 1.0f);
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] Failed to play tarot use sound for {consumable.Id.Entry}: {ex.Message}");
			}

			try
			{
				if (consumable is IsaacTarotConsumable tarot)
				{
					string? voicePath = ResolveTarotVoiceoverPath(tarot);
					if (!string.IsNullOrEmpty(voicePath))
					{
						AudioPlaybackService.Instance?.PlayVoiceover(voicePath, TarotVoiceoverVolume);
					}
				}
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] Failed to play tarot voiceover for {consumable.Id.Entry}: {ex.Message}");
			}
			return;
		}

		if (!string.IsNullOrEmpty(consumable.EmbeddedUseSfx))
		{
			try
			{
				if (consumable.EmbeddedUseSfx.StartsWith("res://", StringComparison.OrdinalIgnoreCase))
				{
					AudioPlaybackService.Instance?.PlaySound(consumable.EmbeddedUseSfx, TarotUseSoundVolume);
				}
				else
				{
					EmbeddedAssetHelper.PlayEmbeddedWav(consumable.EmbeddedUseSfx, linearVolume: TarotUseSoundVolume, pitchScale: 1.0f);
				}
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] Failed to play embedded use sound for {consumable.Id.Entry}: {ex.Message}");
			}
		}

		if (!string.IsNullOrEmpty(consumable.VoiceoverPckPath))
		{
			try
			{
				EmbeddedAssetHelper.PlayPckWav(consumable.VoiceoverPckPath, linearVolume: 0.65f, pitchScale: 1.0f);
			}
			catch (Exception ex)
			{
				Log.Warn($"[IsaacPlugin] Failed to play voiceover for {consumable.Id.Entry}: {ex.Message}");
			}
		}
	}

	public static void PlayConsumableVoiceoverOnly(IsaacConsumable consumable)
	{
		if (consumable == null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		if (consumable is IsaacTarotConsumable tarot)
		{
			string? voicePath = ResolveTarotVoiceoverPath(tarot);
			if (!string.IsNullOrEmpty(voicePath))
			{
				AudioPlaybackService.Instance?.PlayVoiceover(voicePath, TarotVoiceoverVolume);
			}
			return;
		}
		if (!string.IsNullOrEmpty(consumable.VoiceoverPckPath))
		{
			EmbeddedAssetHelper.PlayPckWav(consumable.VoiceoverPckPath, linearVolume: 0.65f, pitchScale: 1.0f);
		}
	}

	private static string? ResolveTarotVoiceoverPath(IsaacTarotConsumable tarot)
	{
		string? basePath = tarot.ArcanaNumber switch
		{
			0 => AudioClipIds.TAROT_FOOL,
			1 => AudioClipIds.TAROT_MAGICIAN,
			2 => AudioClipIds.TAROT_HIGH_PRIESTESS,
			3 => AudioClipIds.TAROT_EMPRESS,
			4 => AudioClipIds.TAROT_EMPEROR,
			5 => AudioClipIds.TAROT_HIEROPHANT,
			6 => AudioClipIds.TAROT_LOVERS,
			7 => AudioClipIds.TAROT_CHARIOT,
			8 => AudioClipIds.TAROT_JUSTICE,
			9 => AudioClipIds.TAROT_HERMIT,
			10 => AudioClipIds.TAROT_WHEEL_OF_FORTUNE,
			11 => AudioClipIds.TAROT_STRENGTH,
			12 => AudioClipIds.TAROT_HANGED_MAN,
			13 => AudioClipIds.TAROT_DEATH,
			14 => AudioClipIds.TAROT_TEMPERANCE,
			15 => AudioClipIds.TAROT_DEVIL,
			16 => AudioClipIds.TAROT_TOWER,
			17 => AudioClipIds.TAROT_STAR,
			18 => AudioClipIds.TAROT_MOON,
			19 => AudioClipIds.TAROT_SUN,
			20 => AudioClipIds.TAROT_JUDGEMENT,
			21 => AudioClipIds.TAROT_WORLD,
			_ => null
		};
		if (basePath == null)
		{
			return null;
		}
		return tarot.IsReversed ? AudioClipIds.Reversed(basePath) : basePath;
	}

	internal static ConsumableRunSaveData EnsureRunSaveData()
	{
		if (IsaacPlugin.modSave.Consumables == null)
		{
			IsaacPlugin.modSave.Consumables = new ConsumableRunSaveData();
		}
		IsaacPlugin.modSave.Consumables.Players ??= new Dictionary<ulong, ConsumablePlayerSaveData>();
		IsaacPlugin.modSave.Consumables.PillColorToEffect ??= new Dictionary<string, string>();
		IsaacPlugin.modSave.Consumables.IdentifiedPillColors ??= new List<string>();
		return IsaacPlugin.modSave.Consumables;
	}

	public static ConsumablePlayerSaveData? GetPlayerSaveData(ulong playerNetId, bool createIfMissing)
	{
		ConsumableRunSaveData runData = EnsureRunSaveData();
		if (runData.Players.TryGetValue(playerNetId, out ConsumablePlayerSaveData? existing) && existing != null)
		{
			existing.Slots ??= new List<ConsumableSlotSaveData>();
			return existing;
		}
		if (!createIfMissing)
		{
			return null;
		}
		ConsumablePlayerSaveData created = new ConsumablePlayerSaveData();
		runData.Players[playerNetId] = created;
		return created;
	}

	public static ConsumablePlayerSaveData GetOrCreatePlayerSaveData(ulong playerNetId)
	{
		return GetPlayerSaveData(playerNetId, createIfMissing: true)!;
	}

	public static void RecordLastUsedActiveRelic(Player? owner, RelicModel? relic)
	{
		if (owner == null || relic == null || ConsumableHelpers.IsInsideActiveReplay || ConsumableHelpers.IsInsideMimic)
		{
			return;
		}
		string entry = relic.Id.Entry;
		if (ExcludedActiveRelicIds.Contains(entry))
		{
			return;
		}
		ConsumablePlayerSaveData data = GetOrCreatePlayerSaveData(owner.NetId);
		data.LastUsedActiveRelicId = entry;
		data.LastUsedActionKind = 2;
	}

	public static void ResetForNewRun(RunState runState)
	{
		ConsumableRunSaveData runData = EnsureRunSaveData();
		runData.Players.Clear();
		runData.PillColorToEffect.Clear();
		runData.IdentifiedPillColors.Clear();
		runData.PillRngSeed = 0UL;
		runData.PillRngCounter = 0;
		runData.LastGoldPillEffectId = -1;
		runData.LastGoldPillWasHorse = false;
		runData.AnsuzRevealedActIndex = -1;
		runData.AnsuzRevealedUnknownRooms.Clear();
		runData.CrackedKeyUsedActIndex = -1;
		_lastRoomWasMerchant = false;
		IsaacJokerRoom.OpenedViaJoker = false;
		ConsumableHelpers.ResetSubEventState();
		ConsumableSystemPatches.ResetTransientState();
		EnsurePlayersInitialized(runState);
		PillSystemManager.InitializeForNewRun(runState);
		Log.Info("[IsaacPlugin] ConsumableManager reset for new run.");
	}

	public static void EnsurePlayersInitialized(RunState runState)
	{
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			GetOrCreatePlayerSaveData(player.NetId);
		}
	}

	public static void OnSaveLoaded()
	{
		EnsureRunSaveData();
		ConsumableHelpers.ResetSubEventState();
		ConsumableSystemPatches.ResetTransientState();
		_lastRoomWasMerchant = RunManager.Instance?.DebugOnlyGetState()?.CurrentRoom is MerchantRoom;
		PillSystemManager.EnsureRunMappingInitialized();
		RestoreAllActivePlayers();
		PillSystemManager.RefreshPotionBarUi();
	}

	public static void SaveSlotState(Player player, int slotIndex, IsaacConsumable consumable)
	{
		if (player == null || consumable == null || slotIndex < 0)
		{
			return;
		}
		ConsumablePlayerSaveData playerSave = GetOrCreatePlayerSaveData(player.NetId);
		playerSave.Slots.RemoveAll((ConsumableSlotSaveData s) => s.SlotIndex == slotIndex);
		playerSave.Slots.Add(new ConsumableSlotSaveData
		{
			SlotIndex = slotIndex,
			ModelIdEntry = consumable.Id.Entry,
			RemainingUses = consumable.RuntimeState.RemainingUses,
			BoundEffectId = consumable.RuntimeState.BoundEffectId,
			PillColorId = consumable.RuntimeState.PillColorId,
			IsIdentified = consumable.RuntimeState.IsIdentified,
			IsHorsePill = consumable.RuntimeState.IsHorsePill,
			GoldUsesCount = consumable.RuntimeState.GoldUsesCount
		});
	}

	public static void ClearSlotState(ulong playerNetId, int slotIndex)
	{
		if (slotIndex < 0)
		{
			return;
		}
		ConsumablePlayerSaveData? playerSave = GetPlayerSaveData(playerNetId, createIfMissing: false);
		playerSave?.Slots.RemoveAll((ConsumableSlotSaveData s) => s.SlotIndex == slotIndex);
	}

	public static void RestoreSlotStatesForPlayer(Player player)
	{
		if (player == null)
		{
			return;
		}
		ConsumablePlayerSaveData? playerSave = GetPlayerSaveData(player.NetId, createIfMissing: false);
		if (playerSave == null || playerSave.Slots == null || playerSave.Slots.Count == 0)
		{
			return;
		}
		for (int i = 0; i < player.PotionSlots.Count; i++)
		{
			if (player.PotionSlots[i] is not IsaacConsumable consumable)
			{
				continue;
			}
			ConsumableSlotSaveData? saved = playerSave.Slots.Find((ConsumableSlotSaveData s) => s.SlotIndex == i && s.ModelIdEntry == consumable.Id.Entry);
			if (saved != null)
			{
				consumable.RuntimeState.RemainingUses = Math.Max(1, saved.RemainingUses);
				consumable.RuntimeState.BoundEffectId = saved.BoundEffectId;
				consumable.RuntimeState.PillColorId = saved.PillColorId;
				consumable.RuntimeState.IsIdentified = saved.IsIdentified;
				consumable.RuntimeState.IsHorsePill = saved.IsHorsePill;
				consumable.RuntimeState.GoldUsesCount = saved.GoldUsesCount;
			}
			if (consumable is IsaacPillConsumable pill)
			{
				pill.RuntimeState.IsIdentified = PillSystemManager.IsColorIdentified(pill.PillColor);
				pill.RuntimeState.IsHorsePill = pill.IsHorsePill;
			}
		}
	}

	public static void RestoreAllActivePlayers()
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			RestoreSlotStatesForPlayer(player);
		}
	}

	/// <summary>
	/// Safely attempts to grant a consumable into the player's vanilla potion slots.
	/// Never silently overwrites an occupied slot.
	/// </summary>
	public static async Task<PotionProcureResult> TryGrantConsumableAsync(Player player, IsaacConsumable consumable, int slotIndex = -1)
	{
		consumable.AssertMutable();
		PotionProcureResult result = await PotionCmd.TryToProcure(consumable, player, slotIndex);
		if (result.success)
		{
			int actualSlot = player.GetPotionSlotIndex(consumable);
			if (actualSlot >= 0)
			{
				SaveSlotState(player, actualSlot, consumable);
			}
		}
		return result;
	}

	/// <summary>
	/// Explicit safe replacement helper: removes existing potion at <paramref name="slotIndex"/> and places
	/// <paramref name="newConsumable"/> there. Restores the original potion if insertion fails.
	/// </summary>
	public static async Task<PotionProcureResult> TryReplaceSlotAsync(Player player, int slotIndex, IsaacConsumable newConsumable)
	{
		newConsumable.AssertMutable();
		if (slotIndex < 0 || slotIndex >= player.PotionSlots.Count)
		{
			return new PotionProcureResult
			{
				potion = newConsumable,
				success = false,
				failureReason = PotionProcureFailureReason.NotAllowed
			};
		}

		PotionModel? existing = player.GetPotionAtSlotIndex(slotIndex);
		if (existing == null)
		{
			return await TryGrantConsumableAsync(player, newConsumable, slotIndex);
		}

		ConsumableInstanceState? previousState = (existing as IsaacConsumable)?.RuntimeState.Clone();
		await PotionCmd.Discard(existing);
		PotionProcureResult result = await TryGrantConsumableAsync(player, newConsumable, slotIndex);
		if (!result.success)
		{
			PotionModel restoredOld = existing.CanonicalInstance.ToMutable();
			if (restoredOld is IsaacConsumable oldConsumable && previousState != null)
			{
				oldConsumable.RuntimeState = previousState;
			}
			PotionProcureResult rollback = player.AddPotionInternal(restoredOld, slotIndex);
			if (rollback.success && restoredOld is IsaacConsumable restoredIsaac)
			{
				SaveSlotState(player, slotIndex, restoredIsaac);
			}
		}
		return result;
	}

	public static async Task AddPermanentCombatDexterityAsync(PlayerChoiceContext choiceContext, Player player, int amount)
	{
		if (player == null || amount == 0)
		{
			return;
		}
		ConsumablePlayerSaveData data = GetOrCreatePlayerSaveData(player.NetId);
		data.PermanentDexterity += amount;
		IsaacPlugin.BroadcastRunStateIfHost();
		if (CombatManager.Instance.IsInProgress && player.Creature.IsAlive)
		{
			await PowerCmd.Apply<DexterityPower>(choiceContext, player.Creature, amount, player.Creature, null);
		}
	}

	public static async Task AddPermanentCombatStrengthAsync(PlayerChoiceContext choiceContext, Player player, int amount)
	{
		if (player == null || amount == 0)
		{
			return;
		}
		ConsumablePlayerSaveData data = GetOrCreatePlayerSaveData(player.NetId);
		data.PermanentStrength += amount;
		IsaacPlugin.BroadcastRunStateIfHost();
		if (CombatManager.Instance.IsInProgress && player.Creature.IsAlive)
		{
			await PowerCmd.Apply<StrengthPower>(choiceContext, player.Creature, amount, player.Creature, null);
		}
	}

	public static async Task OnBeforeCombatStartAsync(IRunState runState, ICombatState? combatState)
	{
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (!player.Creature.IsAlive)
			{
				continue;
			}
			ConsumablePlayerSaveData? data = GetPlayerSaveData(player.NetId, createIfMissing: false);
			if (data == null)
			{
				continue;
			}
			if (data.PermanentDexterity != 0)
			{
				await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), player.Creature, data.PermanentDexterity, player.Creature, null);
			}
			if (data.PermanentStrength != 0)
			{
				await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), player.Creature, data.PermanentStrength, player.Creature, null);
			}
		}
		await PillSystemManager.OnBeforeCombatStartAsync(runState, combatState);
	}

	public static Task OnAfterCombatEndAsync(IRunState runState, ICombatState? combatState, CombatRoom room)
	{
		return Task.CompletedTask;
	}

	public static async Task OnAfterRoomEnteredAsync(IRunState runState, AbstractRoom room)
	{
		if (runState == null || runState.CurrentRoomCount > 1)
		{
			return;
		}
		bool isMerchant = room is MerchantRoom;
		bool anyChanged = false;
		if (_lastRoomWasMerchant && !isMerchant)
		{
			foreach (Player player in runState.Players)
			{
				ConsumablePlayerSaveData? data = GetPlayerSaveData(player.NetId, createIfMissing: false);
				if (data == null)
				{
					continue;
				}
				if (data.CreditCardFreeShopActive)
				{
					data.CreditCardFreeShopActive = false;
					anyChanged = true;
				}
				if (data.KeeperDiscountShopsRemaining > 0)
				{
					data.KeeperDiscountShopsRemaining--;
					anyChanged = true;
				}
			}
		}
		_lastRoomWasMerchant = isMerchant;

		if (isMerchant)
		{
			foreach (Player player in runState.Players)
			{
				ConsumablePlayerSaveData? data = GetPlayerSaveData(player.NetId, createIfMissing: false);
				if (data != null && data.CreditCardDebt > 0)
				{
					int debt = data.CreditCardDebt;
					data.CreditCardDebt = 0;
					anyChanged = true;
					await ConsumableHelpers.LoseGoldAsync(player, debt);
				}
			}
			RefreshCurrentMerchantPrices();
		}

		if (anyChanged)
		{
			IsaacPlugin.BroadcastRunStateIfHost();
		}
	}

	public static void RefreshCurrentMerchantPrices()
	{
		try
		{
			NMerchantInventory? nInv = NMerchantRoom.Instance?.Inventory;
			MerchantInventory? inv = nInv?.Inventory;
			if (nInv == null || inv == null)
			{
				return;
			}
			foreach (MerchantEntry entry in inv.AllEntries)
			{
				entry.CalcCost();
				entry.OnMerchantInventoryUpdated();
			}
			var slotUpdate = AccessTools.Method(typeof(NMerchantSlot), "UpdateVisual");
			foreach (NMerchantSlot slot in nInv.GetAllSlots())
			{
				slotUpdate?.Invoke(slot, Array.Empty<object>());
			}
			NMerchantCardRemoval? removal = AccessTools.FieldRefAccess<NMerchantInventory, NMerchantCardRemoval>(nInv, "_cardRemovalNode");
			if (removal != null)
			{
				AccessTools.Method(typeof(NMerchantCardRemoval), "UpdateVisual")?.Invoke(removal, Array.Empty<object>());
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to refresh merchant prices: {ex.Message}");
		}
	}

	public static bool AnsuzRevealActUnknownNodes(Player owner)
	{
		RunState? runState = (owner?.RunState as RunState) ?? RunManager.Instance?.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return false;
		}
		ConsumableRunSaveData runData = EnsureRunSaveData();
		int actIndex = runState.CurrentActIndex;
		if (runData.AnsuzRevealedActIndex != actIndex)
		{
			runData.AnsuzRevealedUnknownRooms.Clear();
			runData.AnsuzRevealedActIndex = actIndex;
		}

		Rng rng = new Rng(PillSystemManager.DeriveDeterministicSeed(runState.Rng.StringSeed + $"_ansuz_{actIndex}"), "ansuz");
		UnknownMapPointOdds? baseOdds = runState.Odds?.UnknownMapPoint;
		float monsterW = baseOdds?.MonsterOdds ?? 0.25f;
		float eliteW = baseOdds?.EliteOdds ?? 0.05f;
		float treasureW = baseOdds?.TreasureOdds ?? 0.05f;
		float shopW = baseOdds?.ShopOdds ?? 0.15f;
		float eventW = baseOdds?.EventOdds ?? 0.50f;
		float total = Math.Max(0.001f, monsterW + eliteW + treasureW + shopW + eventW);

		foreach (MapPoint pt in runState.Map.GetAllMapPoints())
		{
			if (pt.PointType != MapPointType.Unknown || runState.VisitedMapCoords.Contains(pt.coord))
			{
				continue;
			}
			string key = FormatCoordKey(pt.coord);
			if (runData.AnsuzRevealedUnknownRooms.ContainsKey(key))
			{
				continue;
			}
			float roll = rng.NextFloat() * total;
			RoomType roomType;
			if (roll < monsterW)
			{
				roomType = RoomType.Monster;
			}
			else if (roll < monsterW + eliteW)
			{
				roomType = RoomType.Elite;
			}
			else if (roll < monsterW + eliteW + treasureW)
			{
				roomType = RoomType.Treasure;
			}
			else if (roll < monsterW + eliteW + treasureW + shopW)
			{
				roomType = RoomType.Shop;
			}
			else
			{
				roomType = RoomType.Event;
			}
			runData.AnsuzRevealedUnknownRooms[key] = roomType.ToString();
		}

		RefreshOpenMapPointVisuals();
		return true;
	}

	public static string FormatCoordKey(MapCoord coord) => $"{coord.col},{coord.row}";

	public static bool TryGetAnsuzRevealedRoomType(IRunState? runState, MapCoord coord, out RoomType roomType)
	{
		roomType = RoomType.Event;
		if (runState == null)
		{
			return false;
		}
		ConsumableRunSaveData runData = EnsureRunSaveData();
		if (runData.AnsuzRevealedActIndex != runState.CurrentActIndex || runData.AnsuzRevealedUnknownRooms == null)
		{
			return false;
		}
		if (runData.AnsuzRevealedUnknownRooms.TryGetValue(FormatCoordKey(coord), out string? raw)
			&& Enum.TryParse(raw, out RoomType parsed))
		{
			roomType = parsed;
			return true;
		}
		return false;
	}

	public static void RefreshOpenMapPointVisuals()
	{
		try
		{
			NMapScreen? screen = NMapScreen.Instance;
			if (screen == null)
			{
				return;
			}
			Dictionary<MapCoord, NMapPoint>? dict = AccessTools.FieldRefAccess<NMapScreen, Dictionary<MapCoord, NMapPoint>>(screen, "_mapPointDictionary");
			if (dict == null)
			{
				return;
			}
			foreach (NMapPoint node in dict.Values)
			{
				if (node is NNormalMapPoint normal)
				{
					AccessTools.Method(typeof(NNormalMapPoint), "UpdateIcon")?.Invoke(normal, Array.Empty<object>());
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] Failed to refresh map point visuals: {ex.Message}");
		}
	}
}
