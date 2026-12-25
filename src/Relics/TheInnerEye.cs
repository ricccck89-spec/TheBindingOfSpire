using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class TheInnerEye : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("Times", 3m),
		new IntVar("DamageReduction", 50m)
	};

	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		return MultiShotHelper.ApplyMultiShotHitCount(this, attack, hitCount);
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == base.Owner && cardPlay.Card.Type == CardType.Attack && cardPlay.IsFirstInSeries)
		{
			Flash();
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		return MultiShotHelper.GetMultiShotDamageMultiplier(this, amount, props, dealer, cardSource);
	}
}
