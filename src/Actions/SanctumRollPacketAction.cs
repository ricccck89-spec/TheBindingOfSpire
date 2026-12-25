using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Actions;

public class SanctumRollPacketAction : INetAction, IPacketSerializable
{
	public int _roll;
	public float _devilRoomOpenRate;
	public float _angelRoomOpenRate;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(_roll);
		writer.WriteFloat(_devilRoomOpenRate);
		writer.WriteFloat(_angelRoomOpenRate);
	}

	public void Deserialize(PacketReader reader)
	{
		_roll = reader.ReadInt();
		_devilRoomOpenRate = reader.ReadFloat();
		_angelRoomOpenRate = reader.ReadFloat();
	}

	public GameAction ToGameAction(Player player)
	{
		return new SanctumRollAction(player, _roll, _devilRoomOpenRate, _angelRoomOpenRate);
	}
}
