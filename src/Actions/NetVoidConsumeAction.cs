using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class NetVoidConsumeAction : INetAction, IPacketSerializable
{
	public int relicIndex;

	public ulong ownerNetId;

	public List<ModelId> consumedRelicIds = new List<ModelId>();

	public int goldCost;

	public int maxHpCost;

	public bool isDevilDeal;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(relicIndex);
		writer.WriteULong(ownerNetId);
		writer.WriteFullModelIdList(consumedRelicIds ?? new List<ModelId>());
		writer.WriteInt(goldCost);
		writer.WriteInt(maxHpCost);
		writer.WriteBool(isDevilDeal);
	}

	public void Deserialize(PacketReader reader)
	{
		relicIndex = reader.ReadInt();
		ownerNetId = reader.ReadULong();
		consumedRelicIds = reader.ReadFullModelIdList();
		goldCost = reader.ReadInt();
		maxHpCost = reader.ReadInt();
		isDevilDeal = reader.ReadBool();
	}

	public GameAction ToGameAction(Player player)
	{
		Player owner = RunManager.Instance.DebugOnlyGetState().GetPlayer(ownerNetId) ?? player;
		VoidRelic voidRelic = (VoidRelic)owner.Relics[relicIndex];
		return new VoidConsumeAction(owner, voidRelic, consumedRelicIds, goldCost, maxHpCost, isDevilDeal);
	}
}
