using System;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.UI;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Attaches the compact NBombBar right next to the stacked Devil/Angel chance HUD in NTopBar.
/// </summary>
public static class NTopBarBombPatch
{
	private static NBombBar? _bombBar;
	private static bool _eventSubscribed;

	[HarmonyPatch(typeof(NTopBar), "_Ready")]
	public static class PatchTopBarReady
	{
		public static void Postfix(NTopBar __instance)
		{
			EnsureAttached(__instance);
			Refresh();
		}
	}

	[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
	public static class PatchTopBarInitialize
	{
		public static void Postfix(NTopBar __instance, IRunState runState)
		{
			EnsureAttached(__instance);
			Refresh();
		}
	}

	private static void EnsureAttached(NTopBar topBar)
	{
		try
		{
			if (topBar == null || !GodotObject.IsInstanceValid(topBar))
			{
				return;
			}

			if (!_eventSubscribed)
			{
				_eventSubscribed = true;
				BombCmd.BombsChanged += OnBombsChanged;
			}

			Node? parent = topBar.Gold?.GetParent() ?? topBar.LeftContainer;
			if (parent == null || !GodotObject.IsInstanceValid(parent))
			{
				return;
			}

			Node? existing = parent.GetNodeOrNull(NBombBar.ContainerName);
			if (existing != null && GodotObject.IsInstanceValid(existing))
			{
				existing.QueueFree();
			}

			NBombBar bar = new NBombBar();
			parent.AddChild(bar.Root, forceReadableName: false, Node.InternalMode.Disabled);

			// Place directly to the LEFT of Gold in NTopBar
			if (topBar.Gold != null && GodotObject.IsInstanceValid(topBar.Gold) && topBar.Gold.GetParent() == parent)
			{
				parent.MoveChild(bar.Root, topBar.Gold.GetIndex());
			}

			// Poll lightly so picking up Hot/Fast/Glitter Bombs immediately updates the stacked icon
			Timer pollTimer = new Timer
			{
				Name = "BombPollTimer",
				WaitTime = 0.4,
				Autostart = true,
				OneShot = false
			};
			pollTimer.Timeout += () => Refresh(playFeedback: false);
			bar.Root.AddChild(pollTimer);

			_bombBar = bar;
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Bombs] Failed to attach NBombBar to NTopBar: {ex.Message}");
		}
	}

	private static void OnBombsChanged(Player player, bool playFeedback)
	{
		if (LocalContext.IsMe(player))
		{
			Refresh(playFeedback);
		}
	}

	public static void Refresh(bool playFeedback = false)
	{
		try
		{
			if (_bombBar == null || !_bombBar.IsValid)
			{
				return;
			}
			RunState? runState = RunManager.Instance?.DebugOnlyGetState();
			Player? me = runState != null ? LocalContext.GetMe(runState) : null;
			_bombBar.Refresh(me, playFeedback);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Bombs] Refresh NBombBar failed: {ex.Message}");
		}
	}
}
