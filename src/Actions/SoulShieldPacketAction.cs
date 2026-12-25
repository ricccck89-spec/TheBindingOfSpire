using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class SoulShieldPacketAction : INetAction, IPacketSerializable
{
	public int amount;
	public ulong ownerId;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteInt(amount);
		writer.WriteULong(ownerId);
	}

	public void Deserialize(PacketReader reader)
	{
		amount = reader.ReadInt();
		ownerId = reader.ReadULong();
	}

	public GameAction ToGameAction(Player player)
	{
		Player targetPlayer = RunManager.Instance.DebugOnlyGetState()!.GetPlayer(ownerId)!;
		return new GrantSoulShieldAction(targetPlayer, amount);
	}
}
