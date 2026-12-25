using System.Threading.Tasks;
using BindingOfTheSpire.Trinkets;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Actions;

public class EquipTrinketAction(Player owner, string trinketId, bool isGolden = false) : GameAction()
{
	public override ulong OwnerId => owner.NetId;

	public override GameActionType ActionType => GameActionType.Any;

	protected override Task ExecuteAction()
	{
		if (string.IsNullOrEmpty(trinketId))
		{
			TrinketManager.RemoveTrinket(owner);
		}
		else
		{
			TrinketManager.EquipTrinket(owner, trinketId, isGolden);
		}
		if (RunManager.Instance?.NetService?.Type == NetGameType.Host)
		{
			IsaacPlugin.BroadcastRunStateIfHost();
		}
		return Task.CompletedTask;
	}

	public override INetAction ToNetAction()
	{
		return new NetEquipTrinketAction
		{
			ownerId = owner.NetId,
			trinketId = trinketId ?? string.Empty,
			isGolden = isGolden
		};
	}
}
