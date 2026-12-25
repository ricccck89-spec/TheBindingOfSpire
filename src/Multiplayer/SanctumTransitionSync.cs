using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Patches;

namespace BindingOfTheSpire.Multiplayer;

public class SanctumTransitionSync
{
	private readonly RunState _runState;
	private readonly List<bool> _readyPlayers;

	public SanctumTransitionSync(RunState runState)
	{
		_runState = runState;
		_readyPlayers = Enumerable.Repeat(false, runState.Players.Count).ToList();
	}

	public void SetLocalPlayerReady()
	{
		RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
			new SanctumVoteAction(LocalContext.GetMe(_runState)!)
		);
	}

	public bool IsWaitingForOtherPlayers()
	{
		int localSlotIndex = _runState.GetPlayerSlotIndex(LocalContext.NetId!.Value);
		for (int slotIndex = 0; slotIndex < _readyPlayers.Count; slotIndex++)
		{
			if (slotIndex != localSlotIndex && !_readyPlayers[slotIndex])
			{
				return true;
			}
		}

		return false;
	}

	public async Task OnPlayerReady(Player player)
	{
		_readyPlayers[_runState.GetPlayerSlotIndex(player)] = true;
		if (!_readyPlayers.All(isReady => isReady))
		{
			return;
		}

		await RunManager.Instance.EnterRoomWithoutExitingCurrentRoom(
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.roomToEnter,
			fadeToBlack: true
		);
		RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = true;
		RewardScreenSanctumHook.PatchOnProceedButtonPressed.devilAngelRoomSynchronizer = new SanctumTransitionSync(_runState);

		if (NOverlayStack.Instance?.Peek() is NRewardsScreen rewardsScreen)
		{
			rewardsScreen.HideWaitingForPlayersScreen();
		}
	}
}
