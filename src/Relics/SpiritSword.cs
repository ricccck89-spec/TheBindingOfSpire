using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Cards;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class SpiritSword : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool HasUponPickupEffect => true;

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromCard<SpiritSwordCard>()
	};

	public override async Task AfterObtained()
	{
		Flash();
		CardModel card = base.Owner.RunState.CreateCard(ModelDb.Card<SpiritSwordCard>(), base.Owner);
		CardCmd.PreviewCardPileAdd(await CardPileCmd.Add(card, PileType.Deck), 2f);
	}
}
