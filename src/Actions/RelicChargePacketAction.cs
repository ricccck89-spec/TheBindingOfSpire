using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Serialization;

namespace BindingOfTheSpire.Actions;

public class RelicChargePacketAction : INetAction, IPacketSerializable
{
	public RelicModel relicModel = null!;
	public int chargeAmount;

	public void Serialize(PacketWriter writer)
	{
		writer.WriteModel(ModelDb.GetById<RelicModel>(relicModel.Id));
		writer.WriteInt(chargeAmount);
	}

	public void Deserialize(PacketReader reader)
	{
		relicModel = reader.ReadModel<RelicModel>().ToMutable();
		chargeAmount = reader.ReadInt();
	}

	public GameAction ToGameAction(Player player)
	{
		relicModel.Owner = player;
		return new AddRelicChargeCmdAction(relicModel, chargeAmount);
	}
}
