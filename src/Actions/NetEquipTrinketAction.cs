using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class NetEquipTrinketAction : INetAction, IPacketSerializable
{
	public ulong ownerId;

	public string trinketId = string.Empty;

	public bool isGolden;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteULong(ownerId);
		writer.WriteString(trinketId ?? string.Empty);
		writer.WriteBool(isGolden);
	}

	public void Deserialize(PacketReader reader)
	{
		ownerId = reader.ReadULong();
		trinketId = reader.ReadString();
		isGolden = reader.ReadBool();
	}

	public GameAction ToGameAction(Player player)
	{
		Player owner = RunManager.Instance.DebugOnlyGetState().GetPlayer(ownerId);
		return new EquipTrinketAction(owner, trinketId, isGolden);
	}
}
