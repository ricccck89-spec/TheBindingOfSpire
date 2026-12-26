using System;
using System.Collections.Generic;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Central catalog of all 12 Binding of Isaac transformation sets and fast O(1) piece-to-suit lookup.
/// </summary>
public static class SuitRegistry
{
	private static readonly Func<TransformationSet>[] Factories =
	[
		static () => new FelineTransformation(),
		static () => new CodexTransformation(),
		static () => new SeraphimSuit(),
		static () => new LeviathanSuit(),
		static () => new ConjoinedSuit(),
		static () => new BeelzebubSuit(),
		static () => new SpiderBabySuit(),
		static () => new FunGuySuit(),
		static () => new SuperBumSuit(),
		static () => new BobSuit(),
		static () => new SpunSuit(),
		static () => new YesMotherSuit()
	];

	private static IReadOnlyList<TransformationSet>? _templates;
	private static Dictionary<ModelId, List<TransformationSet>>? _pieceToSuits;
	private static Dictionary<string, ModelId>? _serializedIdToModelId;

	public static TransformationSet[] CreateAllSuits()
	{
		TransformationSet[] suits = new TransformationSet[Factories.Length];
		for (int i = 0; i < Factories.Length; i++)
		{
			suits[i] = Factories[i]();
		}
		return suits;
	}

	public static IReadOnlyList<TransformationSet> AllTemplates
	{
		get
		{
			EnsureIndexBuilt();
			return _templates!;
		}
	}

	public static IReadOnlyList<TransformationSet> GetSuitsForPiece(ModelId pieceId)
	{
		EnsureIndexBuilt();
		if (_pieceToSuits!.TryGetValue(pieceId, out List<TransformationSet>? matches))
		{
			return matches;
		}
		return Array.Empty<TransformationSet>();
	}

	public static bool TryResolveSerializedPieceId(string serializedId, out ModelId modelId)
	{
		EnsureIndexBuilt();
		return _serializedIdToModelId!.TryGetValue(serializedId, out modelId);
	}

	private static void EnsureIndexBuilt()
	{
		if (_templates != null && _pieceToSuits != null && _serializedIdToModelId != null)
		{
			return;
		}

		TransformationSet[] templates = CreateAllSuits();
		Dictionary<ModelId, List<TransformationSet>> map = new();
		Dictionary<string, ModelId> stringMap = new(StringComparer.Ordinal);

		foreach (TransformationSet suit in templates)
		{
			foreach (ModelId pieceId in suit.Components)
			{
				if (!map.TryGetValue(pieceId, out List<TransformationSet>? list))
				{
					list = [];
					map[pieceId] = list;
				}
				if (!list.Contains(suit))
				{
					list.Add(suit);
				}

				string key = pieceId.ToString();
				stringMap.TryAdd(key, pieceId);
			}
		}

		_templates = templates;
		_pieceToSuits = map;
		_serializedIdToModelId = stringMap;
	}
}
