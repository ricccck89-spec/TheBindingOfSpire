using System;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Audio;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Patches;

/// <summary>
/// Hooks NEventRoom to instantiate pure C# Devil/Angel rooms without any .tscn scene files
/// and manage room BGM playback for Angel Room and Planetarium.
/// </summary>
public static class EventRoomUiHook
{
	private static int _bgmVoiceIndex = -1;

	[HarmonyPatch(typeof(NEventRoom), "SetupLayout")]
	public static class PatchSetupLayout
	{
		public static bool Prefix(NEventRoom __instance, ref Task __result)
		{
			EventModel? ev = AccessTools.Field(typeof(NEventRoom), "_event")?.GetValue(__instance) as EventModel;
			if (ev is not IsaacDevilRoom && ev is not IsaacAngelRoom)
			{
				return true;
			}

			if (ev.Node is SanctumEventView)
			{
				__result = Task.CompletedTask;
				return false;
			}

			SanctumEventView customRoom = new SanctumEventView();
			ev.SetNode(customRoom);

			NSceneContainer? container = AccessTools.Field(typeof(NEventRoom), "_eventContainer")?.GetValue(__instance) as NSceneContainer;
			container?.SetCurrentScene(customRoom);

			if (__instance.VfxContainer == null)
			{
				AccessTools.PropertySetter(typeof(NEventRoom), "VfxContainer")?.Invoke(__instance, new object[] { customRoom });
			}

			__result = Task.CompletedTask;
			return false;
		}
	}

	[HarmonyPatch(typeof(NEventRoom), "_Ready")]
	public static class PatchReady
	{
		public static bool Prefix(NEventRoom __instance)
		{
			EventModel? ev = AccessTools.Field(typeof(NEventRoom), "_event")?.GetValue(__instance) as EventModel;
			if (ev is not IsaacDevilRoom && ev is not IsaacAngelRoom)
			{
				return true;
			}

			if (ev.Node != null)
			{
				throw new InvalidOperationException("Tried to create event room, but event already has a node!");
			}

			NSceneContainer container = __instance.GetNode<NSceneContainer>("%EventContainer");
			AccessTools.Field(typeof(NEventRoom), "_eventContainer")?.SetValue(__instance, container);
			NGame.Instance.SetScreenShakeTarget(container);

			SanctumEventView customRoom = new SanctumEventView();
			ev.SetNode(customRoom);
			container.SetCurrentScene(customRoom);
			AccessTools.PropertySetter(typeof(NEventRoom), "VfxContainer")?.Invoke(__instance, new object[] { customRoom });
			return false;
		}

		public static void Postfix(NEventRoom __instance)
		{
			EventModel? ev = AccessTools.Field(typeof(NEventRoom), "_event")?.GetValue(__instance) as EventModel;
			if (ev is IsaacAngelRoom)
			{
				NRunMusicController.Instance?.StopMusic();
				_bgmVoiceIndex = AudioPlaybackService.Instance?.PlaySoundLoop("res://BindingOfTheSpire/audio/music/angel room.ogg", 0.5f) ?? -1;
			}
			else if (ev is IsaacPlanetarium)
			{
				_bgmVoiceIndex = AudioPlaybackService.Instance?.PlaySoundLoop("res://BindingOfTheSpire/audio/music/planetarium.ogg", 0.5f) ?? -1;
			}
		}
	}

	[HarmonyPatch(typeof(NEventRoom), "_ExitTree")]
	public static class PatchExitTree
	{
		public static void Postfix(NEventRoom __instance)
		{
			EventModel? ev = AccessTools.Field(typeof(NEventRoom), "_event")?.GetValue(__instance) as EventModel;
			if (ev is IsaacAngelRoom || ev is IsaacPlanetarium)
			{
				if (_bgmVoiceIndex >= 0)
				{
					AudioPlaybackService.Instance?.StopLoopSound(_bgmVoiceIndex);
					_bgmVoiceIndex = -1;
				}
			}
		}
	}
}
