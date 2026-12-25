using System.Collections.Generic;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Saves;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Trinkets;

namespace BindingOfTheSpire.Utils;

public class PersistentRunState : ISaveSchema, IPacketSerializable
{
	[JsonPropertyName("schema_version")]
	public int SchemaVersion { get; set; }

	[JsonPropertyName("soul_heart")]
	public Dictionary<ulong, int> SoulHeart { get; set; } = new();

	[JsonPropertyName("devil_room_open_rate")]
	public float DevilRoomOpenRate { get; set; }

	[JsonPropertyName("angel_room_open_rate")]
	public float AngelRoomOpenRate { get; set; }

	[JsonPropertyName("deal_with_devil")]
	public Dictionary<ulong, bool> DealWithDevil { get; set; } = new();

	[JsonPropertyName("devil_rate_reduced")]
	public bool DevilRateReduced { get; set; }

	[JsonPropertyName("devil_relic_pool")]
	public List<ModelId>? DevilRelicPool { get; set; }

	[JsonPropertyName("angel_relic_pool")]
	public List<ModelId>? AngelRelicPool { get; set; }

	[JsonPropertyName("consumables")]
	public ConsumableRunSaveData Consumables { get; set; } = new();

	[JsonPropertyName("trinkets")]
	public Dictionary<ulong, List<SerializableTrinketSlot>> EquippedTrinkets { get; set; } = new();

	[JsonPropertyName("swallowed_trinkets")]
	public Dictionary<ulong, List<SerializableTrinketSlot>> SwallowedTrinkets { get; set; } = new();

	[JsonPropertyName("bombs")]
	public Dictionary<ulong, int> Bombs { get; set; } = new();

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(SchemaVersion);

		writer.WriteInt(SoulHeart.Count);
		foreach ((ulong playerNetId, int soulHeartCount) in SoulHeart)
		{
			writer.WriteULong(playerNetId);
			writer.WriteInt(soulHeartCount);
		}

		writer.WriteFloat(DevilRoomOpenRate);
		writer.WriteFloat(AngelRoomOpenRate);

		writer.WriteInt(DealWithDevil.Count);
		foreach ((ulong playerNetId, bool hasDealt) in DealWithDevil)
		{
			writer.WriteULong(playerNetId);
			writer.WriteBool(hasDealt);
		}

		writer.WriteBool(DevilRateReduced);
		writer.WriteFullModelIdList(DevilRelicPool ?? new List<ModelId>());
		writer.WriteFullModelIdList(AngelRelicPool ?? new List<ModelId>());
		(Consumables ?? new ConsumableRunSaveData()).Serialize(writer);

		SerializeTrinketMap(writer, EquippedTrinkets);
		SerializeTrinketMap(writer, SwallowedTrinkets);

		writer.WriteInt(Bombs?.Count ?? 0);
		if (Bombs != null)
		{
			foreach ((ulong playerNetId, int bombCount) in Bombs)
			{
				writer.WriteULong(playerNetId);
				writer.WriteInt(bombCount);
			}
		}
	}

	public void Deserialize(PacketReader reader)
	{
		SchemaVersion = reader.ReadInt();

		int soulHeartEntryCount = reader.ReadInt();
		SoulHeart = new Dictionary<ulong, int>(soulHeartEntryCount);
		for (int index = 0; index < soulHeartEntryCount; index++)
		{
			ulong playerNetId = reader.ReadULong();
			int soulHeartCount = reader.ReadInt();
			SoulHeart[playerNetId] = soulHeartCount;
		}

		DevilRoomOpenRate = reader.ReadFloat();
		AngelRoomOpenRate = reader.ReadFloat();

		int dealEntryCount = reader.ReadInt();
		DealWithDevil = new Dictionary<ulong, bool>(dealEntryCount);
		for (int index = 0; index < dealEntryCount; index++)
		{
			ulong playerNetId = reader.ReadULong();
			bool hasDealt = reader.ReadBool();
			DealWithDevil[playerNetId] = hasDealt;
		}

		DevilRateReduced = reader.ReadBool();
		DevilRelicPool = reader.ReadFullModelIdList();
		AngelRelicPool = reader.ReadFullModelIdList();

		Consumables = new ConsumableRunSaveData();
		Consumables.Deserialize(reader);

		EquippedTrinkets = DeserializeTrinketMap(reader);
		SwallowedTrinkets = DeserializeTrinketMap(reader);

		int bombEntryCount = reader.ReadInt();
		Bombs = new Dictionary<ulong, int>(bombEntryCount);
		for (int index = 0; index < bombEntryCount; index++)
		{
			ulong playerNetId = reader.ReadULong();
			int bombCount = reader.ReadInt();
			Bombs[playerNetId] = bombCount;
		}
	}

	private static void SerializeTrinketMap(PacketWriter writer, Dictionary<ulong, List<SerializableTrinketSlot>>? trinketMap)
	{
		writer.WriteInt(trinketMap?.Count ?? 0);
		if (trinketMap == null)
		{
			return;
		}

		foreach ((ulong playerNetId, List<SerializableTrinketSlot>? slots) in trinketMap)
		{
			writer.WriteULong(playerNetId);
			writer.WriteInt(slots?.Count ?? 0);
			if (slots == null)
			{
				continue;
			}

			foreach (SerializableTrinketSlot slot in slots)
			{
				slot.Serialize(writer);
			}
		}
	}

	private static Dictionary<ulong, List<SerializableTrinketSlot>> DeserializeTrinketMap(PacketReader reader)
	{
		int playerCount = reader.ReadInt();
		Dictionary<ulong, List<SerializableTrinketSlot>> result = new(playerCount);

		for (int playerIndex = 0; playerIndex < playerCount; playerIndex++)
		{
			ulong playerNetId = reader.ReadULong();
			int slotCount = reader.ReadInt();
			List<SerializableTrinketSlot> slots = new(slotCount);
			for (int slotIndex = 0; slotIndex < slotCount; slotIndex++)
			{
				SerializableTrinketSlot slot = new();
				slot.Deserialize(reader);
				slots.Add(slot);
			}

			result[playerNetId] = slots;
		}

		return result;
	}
}
