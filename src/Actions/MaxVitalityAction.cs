using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using BindingOfTheSpire.Patches;

namespace BindingOfTheSpire.Actions;

public class MaxVitalityAction(Player owner, int amount, bool skipLocal = false, bool markDevilDeal = false) : GameAction
{
	public override ulong OwnerId => owner.NetId;

	public override GameActionType ActionType => GameActionType.Any;

	protected override async Task ExecuteAction()
	{
		if (markDevilDeal && owner != null)
		{
			IsaacPlugin.modSave.DealWithDevil[owner.NetId] = true;
			IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
			IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
			NTopBarDevilAngelPatch.Refresh();
		}

		if (owner == null || amount <= 0 || (skipLocal && LocalContext.IsMe(owner)))
		{
			return;
		}

		await CreatureCmd.SetMaxHp(owner.Creature, amount);
	}

	public override INetAction ToNetAction()
	{
		return new MaxVitalityPacketAction
		{
			Owner = owner,
			Amount = amount,
			MarkDevilDeal = markDevilDeal
		};
	}
}
