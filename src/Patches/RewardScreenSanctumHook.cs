using System.Collections.Generic;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rewards;
using MegaCrit.Sts2.Core.Nodes.Screens;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Multiplayer;
using BindingOfTheSpire.Rewards;

namespace BindingOfTheSpire.Patches;

public class RewardScreenSanctumHook
{
	private const string DoorButtonName = "IsaacDoorButton";

	private static bool IsDevilDoorPending =>
		PatchOnProceedButtonPressed.roomToEnter is EventRoom eventRoom && eventRoom.CanonicalEvent is IsaacDevilRoom;

	private static bool DoorPending =>
		!PatchOnProceedButtonPressed.continueOriginal
		&& PatchOnProceedButtonPressed.roomToEnter != null
		&& PatchOnProceedButtonPressed.devilAngelRoomSynchronizer != null;

	/// <summary>
	/// While a Devil/Angel door is pending, the rewards screen shows an extra "enter door" button
	/// and the vanilla proceed button becomes "skip".
	/// </summary>
	[HarmonyPatch(typeof(NRewardsScreen), "_Ready")]
	public static class PatchReady
	{
		public static void Postfix(NRewardsScreen __instance)
		{
			Timer pollTimer = new()
			{
				Name = "IsaacDoorPoll",
				WaitTime = 0.1,
				Autostart = true,
				OneShot = false
			};
			pollTimer.Timeout += () => RefreshDoor(__instance);
			__instance.AddChild(pollTimer);
		}
	}

	private static void RefreshDoor(NRewardsScreen screen)
	{
		if (!GodotObject.IsInstanceValid(screen))
		{
			return;
		}

		NProceedButton? proceedButton = AccessTools.Field(typeof(NRewardsScreen), "_proceedButton")?.GetValue(screen) as NProceedButton;
		Node? existingDoorNode = screen.GetNodeOrNull(DoorButtonName);
		if (!DoorPending)
		{
			existingDoorNode?.QueueFree();
			return;
		}

		if (proceedButton == null)
		{
			return;
		}

		if (existingDoorNode is Control existingDoor)
		{
			// Keep the door button stacked directly above the skip button regardless of animations.
			PlaceAbove(existingDoor, proceedButton);
			return;
		}

		NProceedButton doorButton = PreloadManager.Cache
			.GetScene("res://scenes/ui/proceed_button.tscn")
			.Instantiate<NProceedButton>(PackedScene.GenEditState.Disabled);
		doorButton.Name = DoorButtonName;
		screen.AddChild(doorButton, forceReadableName: false, Node.InternalMode.Disabled);

		string enterLocKey = IsDevilDoorPending ? "DEVIL_DOOR.enter" : "ANGEL_DOOR.enter";
		doorButton.UpdateText(new LocString("relics", enterLocKey));
		doorButton.SetPulseState(isPulsing: true);
		doorButton.Enable();
		PlaceAbove(doorButton, proceedButton);

		proceedButton.UpdateText(new LocString("relics", "DOOR.skip"));
		doorButton.Connect(
			NClickableControl.SignalName.Released,
			Callable.From<NButton>(_ => EnterDoor(screen, doorButton, proceedButton)));
	}

	private static void PlaceAbove(Control doorButton, Control anchorButton)
	{
		float anchorHeight = anchorButton.Size.Y * anchorButton.GetGlobalTransform().Scale.Y;
		Vector2 targetPosition = new(anchorButton.GlobalPosition.X, anchorButton.GlobalPosition.Y - anchorHeight - 24f);
		if (doorButton.GlobalPosition.DistanceTo(targetPosition) > 1f)
		{
			doorButton.GlobalPosition = targetPosition;
		}
	}

	private static void EnterDoor(NRewardsScreen screen, NProceedButton doorButton, NProceedButton proceedButton)
	{
		SanctumTransitionSync? synchronizer = PatchOnProceedButtonPressed.devilAngelRoomSynchronizer;
		if (synchronizer == null)
		{
			return;
		}

		doorButton.Disable();
		proceedButton.Disable();

		if (synchronizer.IsWaitingForOtherPlayers())
		{
			if (AccessTools.Field(typeof(NRewardsScreen), "_waitingForOtherPlayersOverlay")?.GetValue(screen) is Control waitingOverlay)
			{
				waitingOverlay.Visible = true;
			}
		}

		synchronizer.SetLocalPlayerReady();
	}

	[HarmonyPatch(typeof(NRewardsScreen), "OnProceedButtonPressed")]
	public static class PatchOnProceedButtonPressed
	{
		public static bool continueOriginal = true;

		public static AbstractRoom? roomToEnter;

		public static SanctumTransitionSync? devilAngelRoomSynchronizer;

		public static bool Prefix(NRewardsScreen __instance, NButton _)
		{
			if (!continueOriginal && roomToEnter != null)
			{
				// Vanilla proceed button acts as "skip": decline the door and continue normally.
				if (IsDevilDoorPending)
				{
					// Skipping a Devil Room door guarantees an Angel Room on the next Boss.
					NetGameType netType = RunManager.Instance.NetService.Type;
					if (netType is NetGameType.Host or NetGameType.Singleplayer)
					{
						IsaacPlugin.modSave.DevilRoomOpenRate = 0f;
						IsaacPlugin.modSave.AngelRoomOpenRate = 100f;
						IsaacPlugin.BroadcastRunStateIfHost();
						NTopBarDevilAngelPatch.Refresh();
					}
				}

				roomToEnter = null;
				continueOriginal = true;
			}

			return true;
		}
	}

	/// <summary>
	/// When a TrinketReward swaps with the currently equipped trinket, reload the button in place
	/// with the displaced trinket instead of treating it as permanently skipped.
	/// </summary>
	[HarmonyPatch(typeof(NRewardsScreen), nameof(NRewardsScreen.RewardSkippedFrom))]
	public static class PatchRewardSkippedFrom
	{
		public static void Postfix(NRewardsScreen __instance, Control button)
		{
			if (button is not NRewardButton rewardButton
				|| rewardButton.Reward is not TrinketReward trinketReward
				|| !trinketReward.ConsumeSwapFlag())
			{
				return;
			}

			if (AccessTools.Field(typeof(NRewardsScreen), "_skippedRewardButtons")?.GetValue(__instance) is List<Control> skippedButtons)
			{
				skippedButtons.Remove(button);
			}

			if (AccessTools.Field(typeof(NRewardButton), "_iconContainer")?.GetValue(rewardButton) is Control iconContainer)
			{
				foreach (Node child in iconContainer.GetChildren())
				{
					iconContainer.RemoveChild(child);
					child.QueueFree();
				}
			}

			AccessTools.Method(typeof(NRewardButton), "Reload")?.Invoke(rewardButton, null);
			NHoverTipSet.Remove(rewardButton);

			if (rewardButton.HasFocus() || rewardButton.GetGlobalRect().HasPoint(rewardButton.GetViewport().GetMousePosition()))
			{
				NHoverTipSet? tipSet = NHoverTipSet.CreateAndShow(rewardButton, trinketReward.HoverTips);
				tipSet?.SetGlobalPosition(rewardButton.GlobalPosition + Vector2.Left * 45f);
				tipSet?.SetAlignment(rewardButton, HoverTipAlignment.Left);
			}
		}
	}
}
