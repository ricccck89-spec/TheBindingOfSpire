using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Rewards;

/// <summary>
/// Post-combat reward granting Isaac Bombs using the classic bomb sprite.
/// </summary>
public class BombReward(int amount, Player player) : Reward(player)
{
	protected override RewardType RewardType => RewardType.None;

	public override int RewardsSetIndex => 5;

	public int Amount { get; } = amount;

	public override LocString Description
	{
		get
		{
			LocString description = new("stats_screen", "ISAAC_BOMB_REWARD");
			description.Add("bombs", Amount);
			return description;
		}
	}

	public override bool IsPopulated => Amount > 0;

	public override void Populate()
	{
	}

	public override Control? CreateIcon()
	{
		if (TestMode.IsOn)
		{
			return null;
		}

		TextureRect rect = new TextureRect
		{
			Texture = BombVisualHelper.GetBombTexture(hasHot: false, hasFast: false, hasGlitter: false),
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
			TextureFilter = CanvasItem.TextureFilterEnum.Nearest
		};
		rect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		return rect;
	}

	protected override Task<bool> OnSelect()
	{
		Log.Info($"[IsaacPlugin.Bombs] BombReward OnSelect x{Amount} for player {Player.NetId}.");
		BombCmd.AddBombs(Player, Amount, playFeedback: LocalContext.IsMe(Player));
		if (RunManager.Instance?.NetService?.Type == NetGameType.Host)
		{
			IsaacPlugin.BroadcastRunStateIfHost();
		}
		return Task.FromResult(true);
	}

	public override void MarkContentAsSeen()
	{
	}
}
