using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Relics;

public class SacredHeart : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 350;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(10m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<SacredHeartPower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override async Task AfterObtained()
	{
		Flash();
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);

		List<CardModel> removableCurses = Owner.Deck.Cards
			.Where(card => card.Type == CardType.Curse && card is not BlackCandleCard)
			.ToList();

		if (removableCurses.Count > 0)
		{
			CardModel toPurify = Owner.RunState.Rng.Niche.NextItem(removableCurses);
			await CardPileCmd.RemoveFromDeck(new[] { toPurify });
		}
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		if (!Owner.Creature.HasPower<SacredHeartPower>())
		{
			await PowerCmd.Apply<SacredHeartPower>(
				new ThrowingPlayerChoiceContext(),
				Owner.Creature,
				1m,
				Owner.Creature,
				null);
		}
	}

	public override async Task BeforeSideTurnStart(PlayerChoiceContext choiceContext, CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner.Creature.Side && !Owner.Creature.HasPower<SacredHeartPower>())
		{
			await PowerCmd.Apply<SacredHeartPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
		}
	}
}
