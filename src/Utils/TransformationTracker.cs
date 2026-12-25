using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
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
				tracked.Deck.CardAdded -= HandleItemAcquired;
				tracked.RelicObtained -= HandleRelicAcquired;
			}
		}
	}

	private static readonly Dictionary<Player, List<TransformationSet>> TrackedSuits = new();

	public static IReadOnlyDictionary<Player, List<TransformationSet>> Suits => TrackedSuits;

	public static void ResetAll()
	{
		TrackedSuits.Clear();
	}

	public static void AttachPlayer(Player player)
	{
		TrackedSuits[player] = [];
		player.Deck.CardAdded += HandleItemAcquired;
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

	private static void HandleRelicAcquired(AbstractModel model)
	{
		HandleItemAcquired(model);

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

	public static void HandleItemAcquired(AbstractModel model)
	{
		Player owner = model switch
		{
			RelicModel relic => relic.Owner,
			CardModel card => card.Owner,
			_ => throw new ArgumentException($"Unsupported model type for suit tracking: {model.GetType()}", nameof(model))
		};

		if (!TrackedSuits.TryGetValue(owner, out List<TransformationSet>? bucket))
		{
			return;
		}

		bool triggeredTransformation = false;
		foreach (TransformationSet suit in bucket)
		{
			if (suit.Activated)
			{
				continue;
			}

			Log.Info($"Evaluating suit progress for item: {model.Id}");
			if (suit.TryRecordPiece(model.Id))
			{
				triggeredTransformation = true;
			}
		}

		if (triggeredTransformation)
		{
			AudioPlaybackService.Instance.PlaySound(AudioClipIds.POWER_UP_SPEWER, 0.7f);
		}

		if (model is RelicModel)
		{
			CharacterCostumeOverlay.RefreshPlayerVisuals(owner);
		}
	}
}
