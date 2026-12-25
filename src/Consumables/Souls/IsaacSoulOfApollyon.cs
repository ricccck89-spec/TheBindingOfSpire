using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Apollyon: Exhaust 1 random card in your hand and absorb stats by card type &amp; rarity:
/// Attack -> +2 Strength (+4 Rare); Skill -> +2 Dexterity (+4 Rare); Power -> +5 Max HP (+10 Rare); Other -> +1 Str &amp; +1 Dex.
/// </summary>
public sealed class IsaacSoulOfApollyon : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_apollyon";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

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
		CardModel chosen = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(hand);
		CardType type = chosen.Type;
		bool isRare = chosen.Rarity == CardRarity.Rare;

		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkSlateGray);
		await CardCmd.Exhaust(choiceContext, chosen);

		switch (type)
		{
		case CardType.Attack:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, isRare ? 4m : 2m, Owner.Creature);
			break;
		case CardType.Skill:
			await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, isRare ? 4m : 2m, Owner.Creature);
			break;
		case CardType.Power:
			await ConsumableHelpers.GainMaxHpAsync(Owner.Creature, isRare ? 10m : 5m);
			break;
		default:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, 1m, Owner.Creature);
			await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, 1m, Owner.Creature);
			break;
		}
		return true;
	}
}
