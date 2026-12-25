using System.Threading.Tasks;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Joker: Outside combat, teleport directly into the Devil Room or Angel Room
/// based on current Devil/Angel room probabilities.
/// Enters the Angel Room only when AngelRoomOpenRate &gt; 0 and DevilRoomOpenRate == 0;
/// otherwise always enters the Devil Room.
/// </summary>
public sealed class IsaacCardJoker : IsaacStandardCardConsumable
{
	public override string IconFileName => "joker";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override bool ExcludeFromRandomMimic => true;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_TELEPORT;

	protected override bool CanUseAdditionalCheck()
	{
		if (!ConsumableHelpers.CanEnterSubEvent(Owner))
		{
			return false;
		}
		AbstractRoom? room = Owner.RunState?.CurrentRoom;
		if (room is EventRoom ev && (ev.CanonicalEvent is IsaacJokerRoom || ev.CanonicalEvent is IsaacDevilRoom || ev.CanonicalEvent is IsaacAngelRoom))
		{
			return false;
		}
		return true;
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		float devilRate = global::BindingOfTheSpire.IsaacPlugin.modSave?.DevilRoomOpenRate ?? 0f;
		float angelRate = global::BindingOfTheSpire.IsaacPlugin.modSave?.AngelRoomOpenRate ?? 0f;
		bool enterAngel = angelRate > 0f && devilRate <= 0f;

		IsaacJokerRoom.OpenedViaJoker = true;
		if (enterAngel)
		{
			AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/choir.wav", 0.5f);
			ConsumableHelpers.ScheduleDeferredEnterEvent(ModelDb.Event<IsaacAngelRoom>());
		}
		else
		{
			AudioPlaybackService.Instance?.PlaySound("res://BindingOfTheSpire/audio/sfx/satan_room_appear.wav", 0.5f);
			ConsumableHelpers.ScheduleDeferredEnterEvent(ModelDb.Event<IsaacDevilRoom>());
		}
		return Task.FromResult(true);
	}
}
