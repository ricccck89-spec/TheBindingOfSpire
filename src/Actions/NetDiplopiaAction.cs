using System.Collections.Generic;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Actions;

public class NetDiplopiaAction : INetAction, IPacketSerializable
{
	public int relicIndex;

	public ulong ownerNetId;

	public int mode;

	public List<ModelId> relicIds = new List<ModelId>();

	public List<ModelId> potionIds = new List<ModelId>();

	public int treasureRarity;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(relicIndex);
		writer.WriteULong(ownerNetId);
		writer.WriteInt(mode);
		writer.WriteFullModelIdList(relicIds ?? new List<ModelId>());
		writer.WriteFullModelIdList(potionIds ?? new List<ModelId>());
		writer.WriteInt(treasureRarity);
	}

	public void Deserialize(PacketReader reader)
	{
		relicIndex = reader.ReadInt();
		ownerNetId = reader.ReadULong();
		mode = reader.ReadInt();
		relicIds = reader.ReadFullModelIdList();
		potionIds = reader.ReadFullModelIdList();
		treasureRarity = reader.ReadInt();
	}

	public GameAction ToGameAction(Player player)
	{
		Player owner = RunManager.Instance.DebugOnlyGetState().GetPlayer(ownerNetId) ?? player;
		Diplopia relic = (Diplopia)owner.Relics[relicIndex];
		return new DiplopiaAction(owner, relic, mode, relicIds, potionIds, treasureRarity);
	}
}
