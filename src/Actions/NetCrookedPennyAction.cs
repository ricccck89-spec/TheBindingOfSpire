using System.Collections.Generic;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class NetCrookedPennyAction : INetAction, IPacketSerializable
{
	public int relicIndex;

	public ulong ownerNetId;

	public int mode;

	public List<ModelId> relicIds = new List<ModelId>();

	public List<ModelId> potionIds = new List<ModelId>();

	public List<ModelId> cardIds = new List<ModelId>();

	public List<int> cardUpgrades = new List<int>();

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(relicIndex);
		writer.WriteULong(ownerNetId);
		writer.WriteInt(mode);
		writer.WriteFullModelIdList(relicIds ?? new List<ModelId>());
		writer.WriteFullModelIdList(potionIds ?? new List<ModelId>());
		writer.WriteFullModelIdList(cardIds ?? new List<ModelId>());
		List<int> upgrades = cardUpgrades ?? new List<int>();
		writer.WriteInt(upgrades.Count);
		foreach (int level in upgrades)
		{
			writer.WriteInt(level);
		}
	}

	public void Deserialize(PacketReader reader)
	{
		relicIndex = reader.ReadInt();
		ownerNetId = reader.ReadULong();
		mode = reader.ReadInt();
		relicIds = reader.ReadFullModelIdList();
		potionIds = reader.ReadFullModelIdList();
		cardIds = reader.ReadFullModelIdList();
		int count = reader.ReadInt();
		cardUpgrades = new List<int>(count);
		for (int i = 0; i < count; i++)
		{
			cardUpgrades.Add(reader.ReadInt());
		}
	}

	public GameAction ToGameAction(Player player)
	{
		Player owner = RunManager.Instance.DebugOnlyGetState().GetPlayer(ownerNetId) ?? player;
		CrookedPenny relic = (CrookedPenny)owner.Relics[relicIndex];
		return new CrookedPennyAction(owner, relic, mode, relicIds, potionIds, cardIds, cardUpgrades);
	}
}
