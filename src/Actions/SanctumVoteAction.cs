using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using BindingOfTheSpire.Patches;

namespace BindingOfTheSpire.Actions;

public class SanctumVoteAction(Player player) : GameAction
{
	public override ulong OwnerId => player.NetId;

	public override GameActionType ActionType => GameActionType.NonCombat;

	protected override Task ExecuteAction()
	{
		return RewardScreenSanctumHook.PatchOnProceedButtonPressed.devilAngelRoomSynchronizer.OnPlayerReady(player);
	}

	public override INetAction ToNetAction()
	{
		return new SanctumVotePacketAction();
	}
}
