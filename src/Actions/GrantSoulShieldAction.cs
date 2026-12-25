using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using BindingOfTheSpire.Commands;

namespace BindingOfTheSpire.Actions;

public class GrantSoulShieldAction(Player owner, int amount) : GameAction
{
	public override ulong OwnerId => owner.NetId;

	public override GameActionType ActionType => GameActionType.Any;

	protected override Task ExecuteAction()
	{
		return SoulShieldCommand.GainSoulHeart(owner, amount);
	}

	public override INetAction ToNetAction()
	{
		return new SoulShieldPacketAction
		{
			amount = amount,
			ownerId = owner.NetId
		};
	}
}
