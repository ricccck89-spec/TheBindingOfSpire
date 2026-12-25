using System.Collections.Generic;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Consumables;

public sealed class ConsumableSlotSaveData : IPacketSerializable
{
	[JsonPropertyName("slot_index")]
	public int SlotIndex { get; set; }

	[JsonPropertyName("model_id_entry")]
	public string ModelIdEntry { get; set; } = string.Empty;

	[JsonPropertyName("remaining_uses")]
	public int RemainingUses { get; set; } = 1;

	[JsonPropertyName("bound_effect_id")]
	public string? BoundEffectId { get; set; }

	[JsonPropertyName("pill_color_id")]
	public string? PillColorId { get; set; }

	[JsonPropertyName("is_identified")]
	public bool IsIdentified { get; set; } = true;

	[JsonPropertyName("is_horse_pill")]
	public bool IsHorsePill { get; set; }

	[JsonPropertyName("gold_uses_count")]
	public int GoldUsesCount { get; set; }

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(SlotIndex);
		writer.WriteString(ModelIdEntry ?? string.Empty);
		writer.WriteInt(RemainingUses);
		writer.WriteString(BoundEffectId ?? string.Empty);
		writer.WriteString(PillColorId ?? string.Empty);
		writer.WriteBool(IsIdentified);
		writer.WriteBool(IsHorsePill);
		writer.WriteInt(GoldUsesCount);
	}

	public void Deserialize(PacketReader reader)
	{
		SlotIndex = reader.ReadInt();
		ModelIdEntry = reader.ReadString();
		RemainingUses = reader.ReadInt();
		string bound = reader.ReadString();
		BoundEffectId = string.IsNullOrEmpty(bound) ? null : bound;
		string color = reader.ReadString();
		PillColorId = string.IsNullOrEmpty(color) ? null : color;
		IsIdentified = reader.ReadBool();
		IsHorsePill = reader.ReadBool();
		GoldUsesCount = reader.ReadInt();
	}
}

public sealed class ConsumablePlayerSaveData : IPacketSerializable
{
	[JsonPropertyName("luck")]
	public float Luck { get; set; }

	[JsonPropertyName("permanent_dexterity")]
	public int PermanentDexterity { get; set; }

	[JsonPropertyName("permanent_strength")]
	public int PermanentStrength { get; set; }

	[JsonPropertyName("permanent_draw")]
	public int PermanentDraw { get; set; }

	[JsonPropertyName("last_used_pill_effect_id")]
	public int LastUsedPillEffectId { get; set; } = -1;

	[JsonPropertyName("last_used_pill_was_horse")]
	public bool LastUsedPillWasHorse { get; set; }

	[JsonPropertyName("puberty_use_count")]
	public int PubertyUseCount { get; set; }

	[JsonPropertyName("pending_question_mark_normal")]
	public int PendingQuestionMarkNormal { get; set; }

	[JsonPropertyName("pending_question_mark_horse")]
	public int PendingQuestionMarkHorse { get; set; }

	[JsonPropertyName("credit_card_debt")]
	public int CreditCardDebt { get; set; }

	[JsonPropertyName("credit_card_free_shop")]
	public bool CreditCardFreeShopActive { get; set; }

	[JsonPropertyName("keeper_discount_shops")]
	public int KeeperDiscountShopsRemaining { get; set; }

	[JsonPropertyName("last_used_consumable_id")]
	public string? LastUsedConsumableId { get; set; }

	[JsonPropertyName("last_used_active_relic_id")]
	public string? LastUsedActiveRelicId { get; set; }

	[JsonPropertyName("last_used_action_kind")]
	public int LastUsedActionKind { get; set; }

	[JsonPropertyName("pending_reward_quality_bias")]
	public int PendingRewardQualityBias { get; set; }

	[JsonPropertyName("slots")]
	public List<ConsumableSlotSaveData> Slots { get; set; } = new List<ConsumableSlotSaveData>();

	public void Serialize(PacketWriter writer)
	{
		writer.WriteFloat(Luck);
		writer.WriteInt(PermanentDexterity);
		writer.WriteInt(PermanentStrength);
		writer.WriteInt(PermanentDraw);
		writer.WriteInt(LastUsedPillEffectId);
		writer.WriteBool(LastUsedPillWasHorse);
		writer.WriteInt(PubertyUseCount);
		writer.WriteInt(PendingQuestionMarkNormal);
		writer.WriteInt(PendingQuestionMarkHorse);
		writer.WriteInt(CreditCardDebt);
		writer.WriteBool(CreditCardFreeShopActive);
		writer.WriteInt(KeeperDiscountShopsRemaining);
		writer.WriteString(LastUsedConsumableId ?? string.Empty);
		writer.WriteString(LastUsedActiveRelicId ?? string.Empty);
		writer.WriteInt(LastUsedActionKind);
		writer.WriteInt(PendingRewardQualityBias);
		List<ConsumableSlotSaveData> slots = Slots ?? new List<ConsumableSlotSaveData>();
		writer.WriteInt(slots.Count);
		foreach (ConsumableSlotSaveData slot in slots)
		{
			slot.Serialize(writer);
		}
	}

	public void Deserialize(PacketReader reader)
	{
		Luck = reader.ReadFloat();
		PermanentDexterity = reader.ReadInt();
		PermanentStrength = reader.ReadInt();
		PermanentDraw = reader.ReadInt();
		LastUsedPillEffectId = reader.ReadInt();
		LastUsedPillWasHorse = reader.ReadBool();
		PubertyUseCount = reader.ReadInt();
		PendingQuestionMarkNormal = reader.ReadInt();
		PendingQuestionMarkHorse = reader.ReadInt();
		CreditCardDebt = reader.ReadInt();
		CreditCardFreeShopActive = reader.ReadBool();
		KeeperDiscountShopsRemaining = reader.ReadInt();
		string lastCons = reader.ReadString();
		LastUsedConsumableId = string.IsNullOrEmpty(lastCons) ? null : lastCons;
		string lastRelic = reader.ReadString();
		LastUsedActiveRelicId = string.IsNullOrEmpty(lastRelic) ? null : lastRelic;
		LastUsedActionKind = reader.ReadInt();
		PendingRewardQualityBias = reader.ReadInt();
		int count = reader.ReadInt();
		Slots = new List<ConsumableSlotSaveData>(count);
		for (int i = 0; i < count; i++)
		{
			ConsumableSlotSaveData slot = new ConsumableSlotSaveData();
			slot.Deserialize(reader);
			Slots.Add(slot);
		}
	}
}

public sealed class ConsumableRunSaveData : IPacketSerializable
{
	[JsonPropertyName("players")]
	public Dictionary<ulong, ConsumablePlayerSaveData> Players { get; set; } = new Dictionary<ulong, ConsumablePlayerSaveData>();

	[JsonPropertyName("pill_color_to_effect")]
	public Dictionary<string, string> PillColorToEffect { get; set; } = new Dictionary<string, string>();

	[JsonPropertyName("identified_pill_colors")]
	public List<string> IdentifiedPillColors { get; set; } = new List<string>();

	[JsonPropertyName("pill_rng_seed")]
	public ulong PillRngSeed { get; set; }

	[JsonPropertyName("pill_rng_counter")]
	public int PillRngCounter { get; set; }

	[JsonPropertyName("last_gold_pill_effect_id")]
	public int LastGoldPillEffectId { get; set; } = -1;

	[JsonPropertyName("last_gold_pill_was_horse")]
	public bool LastGoldPillWasHorse { get; set; }

	[JsonPropertyName("ansuz_revealed_act_index")]
	public int AnsuzRevealedActIndex { get; set; } = -1;

	[JsonPropertyName("ansuz_revealed_unknown_rooms")]
	public Dictionary<string, string> AnsuzRevealedUnknownRooms { get; set; } = new Dictionary<string, string>();

	[JsonPropertyName("cracked_key_used_act_index")]
	public int CrackedKeyUsedActIndex { get; set; } = -1;

	public void Serialize(PacketWriter writer)
	{
		Dictionary<ulong, ConsumablePlayerSaveData> players = Players ?? new Dictionary<ulong, ConsumablePlayerSaveData>();
		writer.WriteInt(players.Count);
		foreach (KeyValuePair<ulong, ConsumablePlayerSaveData> kvp in players)
		{
			writer.WriteULong(kvp.Key);
			(kvp.Value ?? new ConsumablePlayerSaveData()).Serialize(writer);
		}

		Dictionary<string, string> colorMap = PillColorToEffect ?? new Dictionary<string, string>();
		writer.WriteInt(colorMap.Count);
		foreach (KeyValuePair<string, string> kvp in colorMap)
		{
			writer.WriteString(kvp.Key ?? string.Empty);
			writer.WriteString(kvp.Value ?? string.Empty);
		}

		List<string> identified = IdentifiedPillColors ?? new List<string>();
		writer.WriteInt(identified.Count);
		foreach (string color in identified)
		{
			writer.WriteString(color ?? string.Empty);
		}

		writer.WriteULong(PillRngSeed);
		writer.WriteInt(PillRngCounter);
		writer.WriteInt(LastGoldPillEffectId);
		writer.WriteBool(LastGoldPillWasHorse);
		writer.WriteInt(AnsuzRevealedActIndex);
		Dictionary<string, string> ansuzMap = AnsuzRevealedUnknownRooms ?? new Dictionary<string, string>();
		writer.WriteInt(ansuzMap.Count);
		foreach (KeyValuePair<string, string> kvp in ansuzMap)
		{
			writer.WriteString(kvp.Key ?? string.Empty);
			writer.WriteString(kvp.Value ?? string.Empty);
		}
		writer.WriteInt(CrackedKeyUsedActIndex);
	}

	public void Deserialize(PacketReader reader)
	{
		int playerCount = reader.ReadInt();
		Players = new Dictionary<ulong, ConsumablePlayerSaveData>(playerCount);
		for (int i = 0; i < playerCount; i++)
		{
			ulong netId = reader.ReadULong();
			ConsumablePlayerSaveData data = new ConsumablePlayerSaveData();
			data.Deserialize(reader);
			Players[netId] = data;
		}

		int mapCount = reader.ReadInt();
		PillColorToEffect = new Dictionary<string, string>(mapCount);
		for (int i = 0; i < mapCount; i++)
		{
			string key = reader.ReadString();
			string val = reader.ReadString();
			if (!string.IsNullOrEmpty(key))
			{
				PillColorToEffect[key] = val;
			}
		}

		int idCount = reader.ReadInt();
		IdentifiedPillColors = new List<string>(idCount);
		for (int i = 0; i < idCount; i++)
		{
			string val = reader.ReadString();
			if (!string.IsNullOrEmpty(val))
			{
				IdentifiedPillColors.Add(val);
			}
		}

		PillRngSeed = reader.ReadULong();
		PillRngCounter = reader.ReadInt();
		LastGoldPillEffectId = reader.ReadInt();
		LastGoldPillWasHorse = reader.ReadBool();
		AnsuzRevealedActIndex = reader.ReadInt();
		int ansuzCount = reader.ReadInt();
		AnsuzRevealedUnknownRooms = new Dictionary<string, string>(ansuzCount);
		for (int i = 0; i < ansuzCount; i++)
		{
			string key = reader.ReadString();
			string val = reader.ReadString();
			if (!string.IsNullOrEmpty(key))
			{
				AnsuzRevealedUnknownRooms[key] = val;
			}
		}
		CrackedKeyUsedActIndex = reader.ReadInt();
	}
}
