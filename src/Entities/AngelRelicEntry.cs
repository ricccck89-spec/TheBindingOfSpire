using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Entities;

public class AngelRelicEntry : PactRelicOffer
{
	public AngelRelicEntry(RelicModel model, Player player)
		: base(model, player)
	{
	}

	public override void CalcCost()
	{
		_cost = 0;
	}

	protected override async Task<(bool, int)> OnTryPurchaseInternal(MerchantInventory? inventory, bool ignoreCost)
	{
		if (Model == null)
		{
			return (false, 0);
		}
		_player.RunState.CurrentMapPointHistoryEntry?.GetEntry(_player.NetId).BoughtRelics.Add(Model.Id);
		await RelicCmd.Obtain(Model, _player);
		RunManager.Instance.RewardSynchronizer.SyncLocalObtainedRelic(Model);

		if (inventory is SanctumOfferBoard roomInventory)
		{
			foreach (PactRelicOffer other in roomInventory.DevilRelicEntries)
			{
				if (other != this && other.IsStocked)
				{
					other.ForceClear();
				}
			}
		}

		return (true, 0);
	}
}
