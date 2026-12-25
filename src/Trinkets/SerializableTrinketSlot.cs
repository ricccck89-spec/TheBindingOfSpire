using System.Collections.Generic;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Trinkets;

/// <summary>
/// Serializable snapshot of a single equipped trinket slot for run saves and multiplayer sync.
/// </summary>
public class SerializableTrinketSlot : IPacketSerializable
{
	[JsonPropertyName("id")]
	public string TrinketId { get; set; } = string.Empty;

	[JsonPropertyName("is_golden")]
	public bool IsGolden { get; set; }

	[JsonPropertyName("counters")]
	public Dictionary<string, int> Counters { get; set; } = new Dictionary<string, int>();

	public void Serialize(PacketWriter writer)
	{
		writer.WriteString(TrinketId ?? string.Empty);
		writer.WriteBool(IsGolden);
		writer.WriteInt(Counters?.Count ?? 0);
		if (Counters != null)
		{
			foreach (KeyValuePair<string, int> kv in Counters)
			{
				writer.WriteString(kv.Key ?? string.Empty);
				writer.WriteInt(kv.Value);
			}
		}
	}

	public void Deserialize(PacketReader reader)
	{
		TrinketId = reader.ReadString();
		IsGolden = reader.ReadBool();
		int count = reader.ReadInt();
		Counters = new Dictionary<string, int>(count);
		for (int i = 0; i < count; i++)
		{
			string key = reader.ReadString();
			int val = reader.ReadInt();
			Counters[key] = val;
		}
	}
}
