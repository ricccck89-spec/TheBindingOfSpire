using System.Collections.Generic;
using System.Text.Json.Serialization;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Trinkets;

namespace BindingOfTheSpire.Utils;

[JsonSerializable(typeof(PersistentRunState))]
[JsonSerializable(typeof(List<PersistentRunState>))]
[JsonSerializable(typeof(Dictionary<string, PersistentRunState>))]
[JsonSerializable(typeof(PersistentProfileState))]
[JsonSerializable(typeof(List<PersistentProfileState>))]
[JsonSerializable(typeof(Dictionary<string, PersistentProfileState>))]
[JsonSerializable(typeof(ConsumableRunSaveData))]
[JsonSerializable(typeof(ConsumablePlayerSaveData))]
[JsonSerializable(typeof(ConsumableSlotSaveData))]
[JsonSerializable(typeof(Dictionary<ulong, ConsumablePlayerSaveData>))]
[JsonSerializable(typeof(List<ConsumableSlotSaveData>))]
[JsonSerializable(typeof(Dictionary<string, string>))]
[JsonSerializable(typeof(List<string>))]
[JsonSerializable(typeof(Dictionary<ulong, int>))]
[JsonSerializable(typeof(Dictionary<ulong, bool>))]
[JsonSerializable(typeof(SerializableTrinketSlot))]
[JsonSerializable(typeof(List<SerializableTrinketSlot>))]
[JsonSerializable(typeof(Dictionary<ulong, List<SerializableTrinketSlot>>))]
[JsonSerializable(typeof(Dictionary<ulong, List<string>>))]
[JsonSerializable(typeof(Dictionary<string, int>))]
public partial class ModSerializationContext : JsonSerializerContext
{
}
