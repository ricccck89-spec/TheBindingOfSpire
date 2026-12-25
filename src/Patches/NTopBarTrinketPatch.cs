using System;
using BindingOfTheSpire.Trinkets;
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
/// Attaches NTrinketBar directly to the right of NTopBar.PotionContainer (Plan A)
/// and updates it strictly via TrinketManager.TrinketChanged events.
/// </summary>
public static class NTopBarTrinketPatch
{
	private static NTrinketBar? _trinketBar;
	private static bool _eventSubscribed;

	[HarmonyPatch(typeof(NTopBar), "_Ready")]
	public static class PatchTopBarReady
	{
		public static void Postfix(NTopBar __instance)
		{
			EnsureAttached(__instance);
			Refresh(force: true);
		}
	}

	[HarmonyPatch(typeof(NTopBar), nameof(NTopBar.Initialize))]
	public static class PatchTopBarInitialize
	{
		public static void Postfix(NTopBar __instance, IRunState runState)
		{
			TrinketManager.RestoreFromSave(runState);
			EnsureAttached(__instance);
			Refresh(force: true);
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

			EnsureEventSubscription();

			if (_trinketBar != null && _trinketBar.IsValid && _trinketBar.Root.IsInsideTree())
			{
				return;
			}

			Node? parent = topBar.Gold?.GetParent() ?? topBar.LeftContainer;
			if (parent == null || !GodotObject.IsInstanceValid(parent))
			{
				Log.Warn("[IsaacPlugin.Trinkets] NTopBar parent container not found.");
				return;
			}

			Node? existing = parent.GetNodeOrNull(NTrinketBar.ContainerName);
			if (existing != null && GodotObject.IsInstanceValid(existing) && _trinketBar != null && _trinketBar.IsValid && _trinketBar.Root == existing)
			{
				return;
			}
			if (existing != null && GodotObject.IsInstanceValid(existing))
			{
				existing.QueueFree();
			}

			NTrinketBar bar = new NTrinketBar();
			parent.AddChild(bar.Root, forceReadableName: false, Node.InternalMode.Disabled);

			int targetIdx = -1;
			Node? potionAnchor = FindDirectChildAnchor(parent, topBar.PotionContainer);
			if (potionAnchor != null)
			{
				targetIdx = potionAnchor.GetIndex() + 1;
				parent.MoveChild(bar.Root, targetIdx);
			}

			_trinketBar = bar;
			Log.Info($"[IsaacPlugin.Trinkets] Attached NTrinketBar to '{parent.Name}' at child index {(targetIdx >= 0 ? targetIdx : bar.Root.GetIndex())}.");
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Trinkets] Failed to attach NTrinketBar to NTopBar: {ex.Message}");
		}
	}

	private static Node? FindDirectChildAnchor(Node parent, Node? descendant)
	{
		Node? cur = descendant;
		while (cur != null && GodotObject.IsInstanceValid(cur))
		{
			Node? curParent = cur.GetParent();
			if (curParent == parent)
			{
				return cur;
			}
			cur = curParent;
		}
		return null;
	}

	private static void EnsureEventSubscription()
	{
		if (_eventSubscribed)
		{
			return;
		}
		_eventSubscribed = true;
		TrinketManager.TrinketChanged += OnTrinketChanged;
	}

	private static void OnTrinketChanged(Player player, bool playFeedback)
	{
		if (LocalContext.IsMe(player))
		{
			Refresh(playFeedback: playFeedback, force: true);
		}
	}

	public static void Refresh(bool playFeedback = false, bool force = false)
	{
		try
		{
			if (_trinketBar == null || !_trinketBar.IsValid)
			{
				return;
			}
			RunState? runState = RunManager.Instance?.DebugOnlyGetState();
			Player? me = runState != null ? LocalContext.GetMe(runState) : null;
			_trinketBar.Refresh(me, playFeedback, force);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Trinkets] Refresh NTrinketBar failed: {ex.Message}");
		}
	}

	public static void FlashIfLocal(Player? player)
	{
		if (player == null || !LocalContext.IsMe(player))
		{
			return;
		}
		if (_trinketBar != null && _trinketBar.IsValid)
		{
			_trinketBar.Flash();
		}
	}

	public static void ResetUiRefs()
	{
		_trinketBar = null;
	}
}
