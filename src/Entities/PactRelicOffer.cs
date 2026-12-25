using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Entities;

public class PactRelicOffer : MerchantEntry
{
	private bool _dealInFlight;

	public bool CanAffordPact => Cost < _player.Creature.MaxHp;
	public RelicModel? Model { get; private set; }
	public override bool IsStocked => Model != null;

	public PactRelicOffer(RelicModel relic, Player player)
		: base(player)
	{
		AssignRelic(relic);
	}

	public void AssignRelic(RelicModel relic)
	{
		relic.AssertMutable();
		Model = relic;
		CalcCost();
		SaveManager.Instance.MarkRelicAsSeen(Model);
	}

	public override void CalcCost()
	{
		_cost = DevilAngelPoolHelper.CalculateDevilMaxHpCost(Model, _player);
	}

	protected override async Task<(bool, int)> OnTryPurchaseInternal(MerchantInventory? inventory, bool ignoreCost)
	{
		if (Model == null)
		{
			return (false, 0);
		}

		if (!ignoreCost)
		{
			await CreatureCmd.SetMaxHp(_player.Creature, Math.Max(1, _player.Creature.MaxHp - Cost));
		}

		IsaacPlugin.modSave.DealWithDevil[_player.NetId] = true;
		IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
		IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
		IsaacPlugin.BroadcastRunStateIfHost();
		NTopBarDevilAngelPatch.Refresh();

		_player.RunState.CurrentMapPointHistoryEntry?.GetEntry(_player.NetId).BoughtRelics.Add(Model.Id);
		await RelicCmd.Obtain(Model, _player);
		RunManager.Instance.RewardSynchronizer.SyncLocalObtainedRelic(Model);

		if (RunManager.Instance.NetService.Type != NetGameType.Singleplayer)
		{
			int remoteMaxHp = ignoreCost ? -1 : _player.Creature.MaxHp;
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(
				new MaxVitalityAction(_player, remoteMaxHp, skipLocal: true, markDevilDeal: true));
		}

		return (true, ignoreCost ? 0 : Cost);
	}

	protected override void ClearAfterPurchase() => Model = null;

	public void ForceClear()
	{
		Model = null;
		OnMerchantInventoryUpdated();
	}

	protected override void RestockAfterPurchase(MerchantInventory inventory)
	{
	}

	public async Task<bool> AttemptBloodPactAsync(MerchantInventory? inventory, bool ignoreCost = false)
	{
		if (_dealInFlight || !IsStocked)
		{
			return false;
		}

		if (!ignoreCost && !CanAffordPact)
		{
			InvokePurchaseFailed(PurchaseStatus.FailureGold);
			return false;
		}

		_dealInFlight = true;
		try
		{
			(bool ok, int hpPaid) = await OnTryPurchaseInternal(inventory, ignoreCost);
			if (!ok)
			{
				return false;
			}

			bool refill = _player.RunState.CurrentRoom is MerchantRoom
				&& Hook.ShouldRefillMerchantEntry(_player.RunState, this, _player);
			if (refill)
			{
				RestockAfterPurchase(inventory!);
			}
			else
			{
				ClearAfterPurchase();
			}

			await Hook.AfterItemPurchased(_player.RunState, _player, this, hpPaid);
			InvokePurchaseCompleted(this);
			return true;
		}
		finally
		{
			_dealInFlight = false;
		}
	}
}
