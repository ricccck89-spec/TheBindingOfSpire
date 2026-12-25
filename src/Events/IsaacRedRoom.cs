using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Events;

/// <summary>
/// Red Room hidden exploration event unlocked once per act via Cracked Key.
/// </summary>
public class IsaacRedRoom : EventModel
{
	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		EventOption chestOpt = new EventOption(this, OpenRedChest, "ISAAC_RED_ROOM.pages.INITIAL.options.RED_CHEST");
		EventOption tomeOpt = new EventOption(this, ReadForbiddenTome, "ISAAC_RED_ROOM.pages.INITIAL.options.FORBIDDEN_TOME");
		bool canOfferBlood = base.Owner != null && base.Owner.Creature.CurrentHp > 1;
		EventOption altarOpt = new EventOption(this, canOfferBlood ? UseBloodAltar : null, "ISAAC_RED_ROOM.pages.INITIAL.options.BLOOD_ALTAR");
		EventOption leaveOpt = new EventOption(this, Leave, "ISAAC_RED_ROOM.pages.INITIAL.options.LEAVE");
		return new EventOption[] { chestOpt, tomeOpt, altarOpt, leaveOpt };
	}

	private async Task OpenRedChest()
	{
		if (base.Owner != null)
		{
			Rng rng = base.Owner.PlayerRng.Rewards;
			RelicModel relic = RelicFactory.PullNextRelicFromBack(base.Owner, RelicFactory.RollRarity(rng), (RelicModel _) => true).ToMutable();
			await RelicCmd.Obtain(relic, base.Owner);
		}
		SetEventFinished(L10NLookup("ISAAC_RED_ROOM.pages.AFTER_CHEST.description"));
	}

	private async Task ReadForbiddenTome()
	{
		if (base.Owner != null)
		{
			Rng rng = base.Owner.PlayerRng.Rewards;
			List<CardModel> rarePool = base.Owner.Character.CardPool
				.GetUnlockedCards(base.Owner.UnlockState, base.Owner.RunState.CardMultiplayerConstraint)
				.Where((CardModel c) => c.Rarity == CardRarity.Rare && c.Type != CardType.Curse && c.Type != CardType.Status)
				.ToList();
			if (rarePool.Count == 0)
			{
				rarePool = ModelDb.AllCards.Where((CardModel c) => c.Rarity == CardRarity.Rare).ToList();
			}
			if (rarePool.Count > 0)
			{
				CardModel card = base.Owner.RunState.CreateCard(rng.NextItem(rarePool), base.Owner);
				CardPileAddResult addResult = await CardPileCmd.Add(card, PileType.Deck);
				CardCmd.PreviewCardPileAdd(addResult);
			}
			if (base.Owner.HasOpenPotionSlots)
			{
				await ConsumableHelpers.GrantRandomConsumableAsync(base.Owner);
			}
			else
			{
				await ConsumableHelpers.GainGoldAsync(base.Owner, 25m);
			}
		}
		SetEventFinished(L10NLookup("ISAAC_RED_ROOM.pages.AFTER_TOME.description"));
	}

	private async Task UseBloodAltar()
	{
		if (base.Owner != null)
		{
			await ConsumableHelpers.LoseHpNonLethalAsync(new ThrowingPlayerChoiceContext(), base.Owner.Creature, 10);
			RelicModel relic = RelicFactory.PullNextRelicFromBack(base.Owner, RelicRarity.Rare, (RelicModel _) => true).ToMutable();
			await RelicCmd.Obtain(relic, base.Owner);
			await ConsumableHelpers.GainGoldAsync(base.Owner, 40m);
		}
		SetEventFinished(L10NLookup("ISAAC_RED_ROOM.pages.AFTER_ALTAR.description"));
	}

	private Task Leave()
	{
		SetEventFinished(L10NLookup("ISAAC_RED_ROOM.pages.LEAVE.description"));
		return Task.CompletedTask;
	}
}
