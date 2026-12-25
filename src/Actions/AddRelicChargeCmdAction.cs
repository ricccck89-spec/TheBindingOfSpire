using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Relics;

namespace BindingOfTheSpire.Actions;

public class AddRelicChargeCmdAction(RelicModel relicModel, int chargeAmount) : GameAction
{
	public override ulong OwnerId => relicModel.Owner.NetId;

	public override GameActionType ActionType => GameActionType.Any;

	protected override Task ExecuteAction()
	{
		if (relicModel is IChargeableRelic chargeableRelic)
		{
			chargeableRelic.IncreaseCharge(chargeAmount);
		}

		return Task.CompletedTask;
	}

	public override INetAction ToNetAction()
	{
		return new RelicChargePacketAction
		{
			relicModel = relicModel,
			chargeAmount = chargeAmount
		};
	}
}
