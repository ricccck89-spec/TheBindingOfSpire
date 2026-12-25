using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class MaxVitalityPacketAction : INetAction, IPacketSerializable
{
	public Player Owner = null!;
	public int Amount;
	public bool MarkDevilDeal;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteULong(Owner.NetId);
		writer.WriteInt(Amount);
		writer.WriteBool(MarkDevilDeal);
	}

	public void Deserialize(PacketReader reader)
	{
		Owner = RunManager.Instance.DebugOnlyGetState()!.GetPlayer(reader.ReadULong())!;
		Amount = reader.ReadInt();
		MarkDevilDeal = reader.ReadBool();
	}

	public GameAction ToGameAction(Player player)
	{
		return new MaxVitalityAction(Owner, Amount, skipLocal: false, markDevilDeal: MarkDevilDeal);
	}
}
