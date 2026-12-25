using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Actions;

namespace BindingOfTheSpire.Rewards;

public class SoulShieldDrop(int amount, Player player) : Reward(player)
{
	protected override RewardType RewardType => RewardType.None;

	public override int RewardsSetIndex => 5;

	protected override string IconPath => "res://BindingOfTheSpire/ui/soul_heart.png";

	public int Amount { get; } = amount;

	public override LocString Description
	{
		get
		{
			LocString description = new("stats_screen", "ISAAC_SOUL_HEART_REWARD");
			description.Add("soul", Amount);
			return description;
		}
	}

	public override bool IsPopulated => Amount >= 0;

	public override void Populate()
	{
	}

	protected override Task<bool> OnSelect()
	{
		Log.Info($"SoulShieldDrop OnSelect. Owner netId: {Player.NetId}");
		if (LocalContext.IsMe(Player))
		{
			RunManager.Instance.ActionQueueSynchronizer.RequestEnqueue(new GrantSoulShieldAction(Player, Amount));
		}

		return Task.FromResult(true);
	}

	public override void MarkContentAsSeen()
	{
	}
}
