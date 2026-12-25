using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Black Rune: Exhaust all cards in your hand. For each card exhausted, gain 1 random Strength or Dexterity and draw 1 card.
/// </summary>
public sealed class IsaacRuneBlack : IsaacRuneConsumable
{
	public override string IconFileName => "rune_black";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_DEVIL_CARD;

	protected override bool CanUseAdditionalCheck()
	{
		return PileType.Hand.GetPile(Owner).Cards.Any();
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<CardModel> hand = PileType.Hand.GetPile(Owner).Cards.ToList();
		if (hand.Count == 0)
		{
			return false;
		}
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkSlateBlue);
		int count = hand.Count;
		foreach (CardModel card in hand)
		{
			await CardCmd.Exhaust(choiceContext, card);
		}

		Rng rng = ConsumableHelpers.GetDeterministicRng(Owner);
		int strGain = 0;
		int dexGain = 0;
		for (int i = 0; i < count; i++)
		{
			if (rng.NextInt(2) == 0)
			{
				strGain++;
			}
			else
			{
				dexGain++;
			}
		}
		if (strGain > 0)
		{
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, strGain, Owner.Creature);
		}
		if (dexGain > 0)
		{
			await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, dexGain, Owner.Creature);
		}
		await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, count);
		return true;
	}
}
