using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Events;

/// <summary>
/// Special Beggar / Merchant event summoned by Upright XX - Judgement Tarot card.
/// Donate tiered Gold in exchange for escalating rewards.
/// </summary>
public class IsaacBeggarEvent : EventModel
{
	protected override IReadOnlyList<EventOption> GenerateInitialOptions()
	{
		int gold = base.Owner?.Gold ?? 0;

		EventOption opt15 = new EventOption(this, gold >= 15 ? DonateSmall : null, "ISAAC_BEGGAR_EVENT.pages.INITIAL.options.DONATE_15");
		EventOption opt40 = new EventOption(this, gold >= 40 ? DonateMedium : null, "ISAAC_BEGGAR_EVENT.pages.INITIAL.options.DONATE_40");
		EventOption opt75 = new EventOption(this, gold >= 75 ? DonateLarge : null, "ISAAC_BEGGAR_EVENT.pages.INITIAL.options.DONATE_75");
		EventOption leaveOpt = new EventOption(this, Leave, "ISAAC_BEGGAR_EVENT.pages.INITIAL.options.LEAVE");
		return new EventOption[] { opt15, opt40, opt75, leaveOpt };
	}

	private async Task DonateSmall()
	{
		if (base.Owner != null)
		{
			await ConsumableHelpers.LoseGoldAsync(base.Owner, 15);
			await ConsumableHelpers.HealAsync(base.Owner.Creature, 8m);
			if (base.Owner.HasOpenPotionSlots)
			{
				await ConsumableHelpers.GrantRandomConsumableAsync(base.Owner);
			}
			else
			{
				await ConsumableHelpers.GainMaxHpAsync(base.Owner.Creature, 3m);
			}
		}
		SetEventFinished(L10NLookup("ISAAC_BEGGAR_EVENT.pages.AFTER_15.description"));
	}

	private async Task DonateMedium()
	{
		if (base.Owner != null)
		{
			await ConsumableHelpers.LoseGoldAsync(base.Owner, 40);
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
				CardPileAddResult result = await CardPileCmd.Add(card, PileType.Deck);
				CardCmd.PreviewCardPileAdd(result);
			}
		}
		SetEventFinished(L10NLookup("ISAAC_BEGGAR_EVENT.pages.AFTER_40.description"));
	}

	private async Task DonateLarge()
	{
		if (base.Owner != null)
		{
			await ConsumableHelpers.LoseGoldAsync(base.Owner, 75);
			RelicModel relic = RelicFactory.PullNextRelicFromBack(base.Owner, RelicFactory.RollRarityForReward(base.Owner), (RelicModel _) => true).ToMutable();
			await RelicCmd.Obtain(relic, base.Owner);
		}
		SetEventFinished(L10NLookup("ISAAC_BEGGAR_EVENT.pages.AFTER_75.description"));
	}

	private Task Leave()
	{
		SetEventFinished(L10NLookup("ISAAC_BEGGAR_EVENT.pages.LEAVE.description"));
		return Task.CompletedTask;
	}
}
