using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.UI;

namespace BindingOfTheSpire.Commands;

public static class RelicPickerCommand
{
	public static async Task FromSimpleGrid(PlayerChoiceContext context, List<RelicModel> relics, Player player, Action<RelicModel> afterSelection)
	{
		if (relics.Count == 0)
		{
			return;
		}

		uint choiceId = RunManager.Instance.PlayerChoiceSynchronizer.ReserveChoiceId(player);
		await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.None);

		if (LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay)
		{
			RelicGridPickerView screen = RelicGridPickerView.Create(relics, afterSelection);
			NOverlayStack.Instance.Push(screen);
			RelicModel selectedRelic = await screen.RelicSelected();
			PlayerChoiceResult choiceResult = PlayerChoiceResult.FromIndexes(new List<int>(1) { relics.IndexOf(selectedRelic) });
			RunManager.Instance.PlayerChoiceSynchronizer.SyncLocalChoice(player, choiceId, choiceResult);
		}
		else
		{
			PlayerChoiceResult remoteChoice = await RunManager.Instance.PlayerChoiceSynchronizer.WaitForRemoteChoice(player, choiceId);
			RelicModel remoteSelectedRelic = relics[remoteChoice.AsIndexes()[0]];
			afterSelection?.Invoke(remoteSelectedRelic);
		}

		await context.SignalPlayerChoiceEnded();
	}
}
