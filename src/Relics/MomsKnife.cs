using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using BindingOfTheSpire.Cards;

namespace BindingOfTheSpire.Relics;

public class MomsKnife : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 400;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<MomsKnifeCard>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	];

	public override async Task AfterObtained()
	{
		CardModel knifeCard = Owner.RunState.CreateCard(ModelDb.Card<MomsKnifeCard>(), Owner);
		CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(knifeCard, PileType.Deck), 2f);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		List<MomsKnifeCard> returningKnives = Owner.PlayerCombatState.DiscardPile.Cards
			.OfType<MomsKnifeCard>()
			.Where(card => card.PendingReturnNextTurn)
			.ToList();
		if (returningKnives.Count == 0)
		{
			return;
		}

		Flash();
		foreach (MomsKnifeCard knife in returningKnives)
		{
			knife.ConsumePendingReturn();
			if (Owner.PlayerCombatState.DiscardPile.Cards.Contains(knife))
			{
				await CardPileCmd.Add(knife, Owner.PlayerCombatState.Hand);
			}
		}
	}
}
