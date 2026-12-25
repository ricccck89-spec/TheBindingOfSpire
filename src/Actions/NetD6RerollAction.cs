using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class NetD6RerollAction : INetAction, IPacketSerializable
{
	public int relicIndex;

	public ulong ownerNetId;

	public int mode;

	public int rewardRelicCount;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(relicIndex);
		writer.WriteULong(ownerNetId);
		writer.WriteInt(mode);
		writer.WriteInt(rewardRelicCount);
	}

	public void Deserialize(PacketReader reader)
	{
		relicIndex = reader.ReadInt();
		ownerNetId = reader.ReadULong();
		mode = reader.ReadInt();
		rewardRelicCount = reader.ReadInt();
	}

	public GameAction ToGameAction(Player player)
	{
		Player owner = RunManager.Instance.DebugOnlyGetState().GetPlayer(ownerNetId) ?? player;
		D6 relic = (D6)owner.Relics[relicIndex];
		return new D6RerollAction(owner, relic, mode, rewardRelicCount);
	}
}
