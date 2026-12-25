using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Events;

/// <summary>
/// Custom event entered via Joker card: choose between entering the Devil Room
/// (pay Max HP for strong Devil relics) or the Angel Room (pay offering for protective/healing Angel relics).
/// </summary>
public class IsaacJokerRoom : EventModel
{
	public static bool OpenedViaJoker { get; set; }

	private bool CanAffordAngelOffering => base.Owner != null && (base.Owner.Gold >= 20 || base.Owner.Creature.CurrentHp > 5);

	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		EventOption devilOpt = new EventOption(this, ChooseDevilRoom, "ISAAC_JOKER_ROOM.pages.INITIAL.options.DEVIL");
		EventOption angelOpt = new EventOption(this, ChooseAngelRoom, "ISAAC_JOKER_ROOM.pages.INITIAL.options.ANGEL");
		if (!CanAffordAngelOffering)
		{
			HarmonyLib.AccessTools.Field(typeof(EventOption), "<IsLocked>k__BackingField")?.SetValue(angelOpt, true);
		}
		EventOption leaveOpt = new EventOption(this, Leave, "ISAAC_JOKER_ROOM.pages.INITIAL.options.LEAVE");
		return new EventOption[] { devilOpt, angelOpt, leaveOpt };
	}

	private async Task ChooseDevilRoom()
	{
		OpenedViaJoker = true;
		AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/satan_room_appear.wav", 0.5f);
		if (HarmonyLib.AccessTools.Method(typeof(RunManager), "ResumePreviousRoom")?.Invoke(RunManager.Instance, Array.Empty<object>()) is Task resumeTask)
		{
			await resumeTask;
		}
		await RunManager.Instance.EnterRoomWithoutExitingCurrentRoom(new EventRoom(ModelDb.Event<IsaacDevilRoom>()), fadeToBlack: true);
	}

	private async Task ChooseAngelRoom()
	{
		if (base.Owner != null)
		{
			if (base.Owner.Gold >= 20)
			{
				await ConsumableHelpers.LoseGoldAsync(base.Owner, 20);
			}
			else
			{
				await ConsumableHelpers.LoseHpNonLethalAsync(new MegaCrit.Sts2.Core.GameActions.Multiplayer.ThrowingPlayerChoiceContext(), base.Owner.Creature, 5);
			}
		}
		OpenedViaJoker = true;
		AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/choir.wav", 0.5f);
		if (HarmonyLib.AccessTools.Method(typeof(RunManager), "ResumePreviousRoom")?.Invoke(RunManager.Instance, Array.Empty<object>()) is Task resumeTask)
		{
			await resumeTask;
		}
		await RunManager.Instance.EnterRoomWithoutExitingCurrentRoom(new EventRoom(ModelDb.Event<IsaacAngelRoom>()), fadeToBlack: true);
	}

	private Task Leave()
	{
		SetEventFinished(L10NLookup("ISAAC_JOKER_ROOM.pages.LEAVE.description"));
		return Task.CompletedTask;
	}
}
