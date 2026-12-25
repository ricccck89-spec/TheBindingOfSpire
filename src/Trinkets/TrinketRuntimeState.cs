using System;
using System.Collections.Generic;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Dynamic per-slot state for an equipped trinket, separating persistent run counters from combat-only temporary state.
/// </summary>
public sealed class TrinketRuntimeState
{
	private readonly Dictionary<string, int> _persistentCounters;
	private readonly Dictionary<string, int> _combatCounters = new Dictionary<string, int>();

	public bool IsGolden { get; set; }

	public IReadOnlyDictionary<string, int> PersistentCounters => _persistentCounters;

	public TrinketRuntimeState(bool isGolden = false, Dictionary<string, int>? persistentCounters = null)
	{
		IsGolden = isGolden;
		_persistentCounters = persistentCounters != null
			? new Dictionary<string, int>(persistentCounters)
			: new Dictionary<string, int>();
	}

	public int GetPersistent(string key, int defaultValue = 0)
	{
		return _persistentCounters.TryGetValue(key, out int value) ? value : defaultValue;
	}

	public void SetPersistent(string key, int value)
	{
		_persistentCounters[key] = value;
	}

	public int IncrementPersistent(string key, int delta = 1)
	{
		int next = GetPersistent(key) + delta;
		_persistentCounters[key] = next;
		return next;
	}

	public int GetCombat(string key, int defaultValue = 0)
	{
		return _combatCounters.TryGetValue(key, out int value) ? value : defaultValue;
	}

	public void SetCombat(string key, int value)
	{
		_combatCounters[key] = value;
	}

	public int IncrementCombat(string key, int delta = 1)
	{
		int next = GetCombat(key) + delta;
		_combatCounters[key] = next;
		return next;
	}

	public void ClearCombatState()
	{
		_combatCounters.Clear();
	}

	public void CopyCombatStateFrom(TrinketRuntimeState? other)
	{
		if (other == null)
		{
			return;
		}
		_combatCounters.Clear();
		foreach (KeyValuePair<string, int> kv in other._combatCounters)
		{
			_combatCounters[kv.Key] = kv.Value;
		}
	}

	public Dictionary<string, int> ExportPersistentCopy()
	{
		return new Dictionary<string, int>(_persistentCounters);
	}
}
