using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Actions;

public class SanctumVotePacketAction : INetAction, IPacketSerializable
{
	public GameAction ToGameAction(Player player)
	{
		return new SanctumVoteAction(player);
	}

	public void Serialize(PacketWriter writer)
	{
	}

	public void Deserialize(PacketReader reader)
	{
	}
}
