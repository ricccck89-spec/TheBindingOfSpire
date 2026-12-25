using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Multiplayer.Transport;

namespace BindingOfTheSpire.Utils;

public struct RunSnapshotPacket : INetMessage, IPacketSerializable
{
	public PersistentRunState ModSave;

	public bool ShouldBroadcast => true;

	public NetTransferMode Mode => NetTransferMode.Reliable;

	public LogLevel LogLevel => LogLevel.Info;

	public bool ShouldBuffer => true;

	public void Serialize(PacketWriter writer)
	{
		writer.Write(ModSave);
	}

	public void Deserialize(PacketReader reader)
	{
		ModSave = reader.Read<PersistentRunState>();
	}
}
