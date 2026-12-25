using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Polyphemus : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer == base.Owner?.Creature && cardSource != null && cardSource.Type == CardType.Attack && !props.HasFlag(ValueProp.Unpowered))
		{
			return 1.6m;
		}
		return 1m;
	}

	public override decimal ModifyHandDraw(Player player, decimal cardsToDraw)
	{
		if (player == base.Owner && cardsToDraw > 1m)
		{
			return cardsToDraw - 1m;
		}
		return cardsToDraw;
	}
}
