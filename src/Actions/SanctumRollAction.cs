using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Actions;

public class SanctumRollAction(Player player, int roll, float devilRoomOpenRate, float angelRoomOpenRate) : GameAction
{
	public override ulong OwnerId => player.NetId;

	public override GameActionType ActionType => GameActionType.Any;

	protected override Task ExecuteAction()
	{
		Log.Info($"Executing SanctumRollAction roll={roll} DevilRoomOpenRate={devilRoomOpenRate}");

		if (roll < devilRoomOpenRate)
		{
			Log.Info("Devil room opened.");
			AudioPlaybackService.Instance.PlaySound(AudioClipIds.SATAN_ROOM_APPEAR, 0.5f);
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.roomToEnter = new EventRoom(ModelDb.Event<IsaacDevilRoom>());
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = false;
		}
		else if (roll < devilRoomOpenRate + angelRoomOpenRate)
		{
			Log.Info("Angel room opened.");
			AudioPlaybackService.Instance.PlaySound(AudioClipIds.CHOIR, 0.5f);
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.roomToEnter = new EventRoom(ModelDb.Event<IsaacAngelRoom>());
			RewardScreenSanctumHook.PatchOnProceedButtonPressed.continueOriginal = false;
		}

		if (RunManager.Instance.NetService.Type is NetGameType.Host or NetGameType.Singleplayer)
		{
			bool anyDevilDealTaken = IsaacPlugin.modSave.DealWithDevil.Values.Any(hasDealt => hasDealt);
			if (!anyDevilDealTaken)
			{
				IsaacPlugin.modSave.DevilRoomOpenRate = 50f;
				IsaacPlugin.modSave.AngelRoomOpenRate = 50f;
			}
			else
			{
				IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
				IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
			}

			IsaacPlugin.modSave.DevilRateReduced = false;
			IsaacPlugin.BroadcastRunStateIfHost();
			NTopBarDevilAngelPatch.Refresh();
		}

		return Task.CompletedTask;
	}

	public override INetAction ToNetAction()
	{
		return new SanctumRollPacketAction
		{
			_roll = roll,
			_devilRoomOpenRate = devilRoomOpenRate,
			_angelRoomOpenRate = angelRoomOpenRate
		};
	}
}
