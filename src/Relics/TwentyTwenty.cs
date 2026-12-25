using System.Linq;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands.Builders;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class TwentyTwenty : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override int ModifyAttackHitCount(AttackCommand attack, int hitCount)
	{
		if (base.Owner?.Relics != null && base.Owner.Relics.Any((RelicModel r) => r is MutantSpider || r is TheInnerEye))
		{
			return hitCount;
		}
		return MultiShotHelper.ApplyMultiShotHitCount(this, attack, hitCount);
	}
}
