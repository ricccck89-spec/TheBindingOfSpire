using System;
using System.Collections.Generic;
using System.Linq;
using BindingOfTheSpire.Trinkets.Items;
using MegaCrit.Sts2.Core.Logging;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Central registry for static trinket definitions. Guarantees unique IDs and definition validity.
/// </summary>
public static class TrinketRegistry
{
	private static readonly Dictionary<string, TrinketDefinition> _definitions = new Dictionary<string, TrinketDefinition>(StringComparer.Ordinal);
	private static readonly List<TrinketDefinition> _orderedDefinitions = new List<TrinketDefinition>();
	private static bool _builtInsRegistered;

	public static void Register(TrinketDefinition definition)
	{
		if (definition == null)
		{
			throw new ArgumentNullException(nameof(definition));
		}
		if (string.IsNullOrWhiteSpace(definition.Id))
		{
			throw new ArgumentException("Trinket id cannot be empty.", nameof(definition));
		}
		if (!definition.Id.Equals(definition.Id.Trim().ToLowerInvariant(), StringComparison.Ordinal))
		{
			throw new ArgumentException($"Trinket id '{definition.Id}' must be trimmed lowercase snake_case.", nameof(definition));
		}
		if (string.IsNullOrWhiteSpace(definition.TitleLocKey) || string.IsNullOrWhiteSpace(definition.DescriptionLocKey))
		{
			throw new ArgumentException($"Trinket '{definition.Id}' must define valid localization keys.", nameof(definition));
		}
		if (string.IsNullOrWhiteSpace(definition.IconFileName))
		{
			throw new ArgumentException($"Trinket '{definition.Id}' must define an icon file name.", nameof(definition));
		}
		if (definition.EffectFactory == null)
		{
			throw new ArgumentException($"Trinket '{definition.Id}' must provide an EffectFactory.", nameof(definition));
		}
		if (_definitions.ContainsKey(definition.Id))
		{
			throw new InvalidOperationException($"Duplicate trinket id registered: '{definition.Id}'.");
		}

		_definitions[definition.Id] = definition;
		_orderedDefinitions.Add(definition);
	}

	public static bool TryGet(string? id, out TrinketDefinition? definition)
	{
		if (string.IsNullOrWhiteSpace(id))
		{
			definition = null;
			return false;
		}
		return _definitions.TryGetValue(id.Trim().ToLowerInvariant(), out definition);
	}

	public static IReadOnlyList<TrinketDefinition> GetAll()
	{
		return _orderedDefinitions;
	}

	public static IReadOnlyList<TrinketDefinition> GetEnabled()
	{
		return _orderedDefinitions.Where((TrinketDefinition d) => d.IsEnabled).ToList();
	}

	public static IReadOnlyList<TrinketDefinition> Query(TrinketRarity? rarity = null, string? tag = null, bool includeDisabled = false)
	{
		return _orderedDefinitions.Where((TrinketDefinition d) =>
		{
			if (!includeDisabled && !d.IsEnabled)
			{
				return false;
			}
			if (rarity.HasValue && d.Rarity != rarity.Value)
			{
				return false;
			}
			if (!string.IsNullOrWhiteSpace(tag) && !d.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))
			{
				return false;
			}
			return true;
		}).ToList();
	}

	public static void RegisterBuiltInTrinkets()
	{
		if (_builtInsRegistered)
		{
			return;
		}
		_builtInsRegistered = true;

		Register(CurvedHornTrinket.CreateDefinition());
		Register(CancerTrinket.CreateDefinition());
		Register(SwallowedPennyTrinket.CreateDefinition());
		Register(BloodyPennyTrinket.CreateDefinition());
		Register(LuckyToeTrinket.CreateDefinition());
		Register(PinkyEyeTrinket.CreateDefinition());
		Register(CrackedCrownTrinket.CreateDefinition());
		Register(BrainWormTrinket.CreateDefinition());
		Register(BlindRageTrinket.CreateDefinition());
		Register(AaaBatteryTrinket.CreateDefinition());
		Register(TickTrinket.CreateDefinition());
		Register(LibertyCapTrinket.CreateDefinition());
		Log.Info($"[IsaacPlugin.Trinkets] Registered {_orderedDefinitions.Count} built-in trinket(s).");
	}
}
