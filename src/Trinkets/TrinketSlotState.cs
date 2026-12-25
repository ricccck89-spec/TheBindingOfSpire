namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Runtime equipped trinket instance binding static definition, effect instance, and mutable slot state.
/// </summary>
public sealed class TrinketSlotState
{
	public TrinketDefinition Definition { get; }

	public ITrinketEffect Effect { get; }

	public TrinketRuntimeState RuntimeState { get; }

	public TrinketSlotState(TrinketDefinition definition, ITrinketEffect effect, TrinketRuntimeState runtimeState)
	{
		Definition = definition;
		Effect = effect;
		RuntimeState = runtimeState;
	}

	public SerializableTrinketSlot ToSerializable()
	{
		return new SerializableTrinketSlot
		{
			TrinketId = Definition.Id,
			IsGolden = RuntimeState.IsGolden,
			Counters = RuntimeState.ExportPersistentCopy()
		};
	}
}
