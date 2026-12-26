using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Utils;

public static class TransformationTracker
{
	[HarmonyPatch(typeof(NGame), nameof(NGame.ReturnToMainMenu))]
	private static class MainMenuCleanupHook
	{
		private static void Prefix()
		{
			foreach (Player tracked in TrackedSuits.Keys)
			{
				tracked.Deck.CardAdded -= HandleItemAcquiredEvent;
				tracked.RelicObtained -= HandleRelicAcquired;
			}
			TrackedSuits.Clear();
			SuitEffectHandler.ResetAll();
		}
	}

	private static readonly Dictionary<Player, List<TransformationSet>> TrackedSuits = new();

	public static IReadOnlyDictionary<Player, List<TransformationSet>> Suits => TrackedSuits;

	public static void ResetAll()
	{
		foreach (Player tracked in TrackedSuits.Keys)
		{
			tracked.Deck.CardAdded -= HandleItemAcquiredEvent;
			tracked.RelicObtained -= HandleRelicAcquired;
		}
		TrackedSuits.Clear();
		SuitEffectHandler.ResetAll();
	}

	public static void InitializeRun(RunState state)
	{
		ResetAll();
		IsaacPlugin.modSave.CollectedSuitPieces ??= new Dictionary<ulong, List<string>>();

		foreach (Player player in state.Players)
		{
			AttachPlayer(player);
			RegisterSuits(player, SuitRegistry.CreateAllSuits());
			RestoreFromSaveAndOwnedItems(player);
		}
	}

	public static void RestoreAllPlayersFromSave(RunState state)
	{
		IsaacPlugin.modSave.CollectedSuitPieces ??= new Dictionary<ulong, List<string>>();

		foreach (Player player in state.Players)
		{
			if (!TrackedSuits.ContainsKey(player))
			{
				AttachPlayer(player);
				RegisterSuits(player, SuitRegistry.CreateAllSuits());
			}
			RestoreFromSaveAndOwnedItems(player);
		}
	}

	public static void AttachPlayer(Player player)
	{
		if (TrackedSuits.ContainsKey(player))
		{
			player.Deck.CardAdded -= HandleItemAcquiredEvent;
			player.RelicObtained -= HandleRelicAcquired;
		}
		TrackedSuits[player] = [];
		player.Deck.CardAdded += HandleItemAcquiredEvent;
		player.RelicObtained += HandleRelicAcquired;
	}

	public static void RegisterSuits(Player player, params TransformationSet[] definitions)
	{
		if (!TrackedSuits.TryGetValue(player, out List<TransformationSet>? bucket))
		{
			bucket = [];
			TrackedSuits[player] = bucket;
		}

		bucket.AddRange(definitions);
	}

	public static bool IsActive(string suitId, Player? player)
	{
		if (player == null || !TrackedSuits.TryGetValue(player, out List<TransformationSet>? bucket))
		{
			return false;
		}

		return bucket.Any(entry => entry.Activated && string.Equals(entry.SuitId, suitId, StringComparison.Ordinal));
	}

	public static bool TryGetSuitState(Player? player, string suitId, out int collected, out int threshold, out bool activated)
	{
		if (player != null && TrackedSuits.TryGetValue(player, out List<TransformationSet>? bucket))
		{
			TransformationSet? match = bucket.FirstOrDefault(entry => string.Equals(entry.SuitId, suitId, StringComparison.Ordinal));
			if (match != null)
			{
				collected = match.CollectedCount;
				threshold = match.Threshold;
				activated = match.Activated;
				return true;
			}
		}

		collected = 0;
		threshold = 3;
		activated = false;
		return false;
	}

	private static void RestoreFromSaveAndOwnedItems(Player player)
	{
		if (!TrackedSuits.TryGetValue(player, out List<TransformationSet>? bucket))
		{
			return;
		}

		if (IsaacPlugin.modSave.CollectedSuitPieces != null
			&& IsaacPlugin.modSave.CollectedSuitPieces.TryGetValue(player.NetId, out List<string>? savedIds)
			&& savedIds != null)
		{
			foreach (string serializedId in savedIds)
			{
				if (SuitRegistry.TryResolveSerializedPieceId(serializedId, out ModelId pieceId))
				{
					foreach (TransformationSet suit in bucket)
					{
						suit.RestorePiece(pieceId);
					}
				}
			}
		}

		foreach (CardModel card in player.Deck.Cards)
		{
			RecordPieceSilent(player, bucket, card.Id);
		}
		foreach (RelicModel relic in player.Relics)
		{
			RecordPieceSilent(player, bucket, relic.Id);
		}

		CharacterCostumeOverlay.RefreshPlayerVisuals(player);
	}

	private static void RecordPieceSilent(Player owner, List<TransformationSet> bucket, ModelId pieceId)
	{
		bool matched = false;
		foreach (TransformationSet suit in bucket)
		{
			if (suit.ContainsPiece(pieceId))
			{
				suit.RestorePiece(pieceId);
				matched = true;
			}
		}

		if (matched)
		{
			PersistCollectedPiece(owner, pieceId);
		}
	}

	private static void PersistCollectedPiece(Player owner, ModelId pieceId)
	{
		IsaacPlugin.modSave.CollectedSuitPieces ??= new Dictionary<ulong, List<string>>();
		if (!IsaacPlugin.modSave.CollectedSuitPieces.TryGetValue(owner.NetId, out List<string>? list) || list == null)
		{
			list = [];
			IsaacPlugin.modSave.CollectedSuitPieces[owner.NetId] = list;
		}

		string serialized = pieceId.ToString();
		if (!list.Contains(serialized))
		{
			list.Add(serialized);
		}
	}

	private static void HandleItemAcquiredEvent(AbstractModel model)
	{
		HandleItemAcquired(model, silent: false);
	}

	private static void HandleRelicAcquired(AbstractModel model)
	{
		HandleItemAcquired(model, silent: false);

		if (model is not RelicModel acquiredRelic || acquiredRelic.Owner?.Relics == null)
		{
			return;
		}

		BingeEater? bingeEater = acquiredRelic.Owner.Relics.OfType<BingeEater>().FirstOrDefault();
		if (bingeEater != null && bingeEater != acquiredRelic)
		{
			TaskHelper.RunSafely(bingeEater.OnFoodRelicObtainedAsync(acquiredRelic));
		}
	}

	public static void HandleItemAcquired(AbstractModel model, bool silent = false)
	{
		Player owner = model switch
		{
			RelicModel relic => relic.Owner,
			CardModel card => card.Owner,
			_ => throw new ArgumentException($"Unsupported model type for suit tracking: {model.GetType()}", nameof(model))
		};

		if (owner == null || !TrackedSuits.TryGetValue(owner, out List<TransformationSet>? bucket))
		{
			return;
		}

		List<TransformationSet> newlyActivated = [];
		bool matchedAny = false;
		foreach (TransformationSet suit in bucket)
		{
			if (!suit.ContainsPiece(model.Id))
			{
				continue;
			}

			matchedAny = true;
			if (suit.TryRecordPiece(model.Id))
			{
				newlyActivated.Add(suit);
			}
		}

		if (matchedAny)
		{
			PersistCollectedPiece(owner, model.Id);
		}

		if (newlyActivated.Count > 0 && !silent)
		{
			AudioPlaybackService.Instance.PlaySound(AudioClipIds.POWER_UP_SPEWER, 0.72f);
			IsaacBannerOverlay.Show(newlyActivated[0].BannerText, 2.4f);

			foreach (TransformationSet activatedSuit in newlyActivated)
			{
				Log.Info($"[IsaacPlugin][Suits] Player {owner.NetId} transformed into {activatedSuit.SuitId}!");
				TaskHelper.RunSafely(SuitEffectHandler.OnSuitActivatedAsync(owner, activatedSuit));
			}
		}

		if (model is RelicModel)
		{
			CharacterCostumeOverlay.RefreshPlayerVisuals(owner);
		}
	}
}
