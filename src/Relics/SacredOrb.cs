using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class SacredOrb : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusMaxHp", 3m),
		new IntVar("BonusHeal", 6m)
	};

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUPERHOLY, 0.58f);
		RelicModel rareRelic = RelicFactory.PullNextRelicFromFront(base.Owner, RelicRarity.Rare);
		if (!rareRelic.IsMutable)
		{
			rareRelic = rareRelic.ToMutable();
		}
		await RelicCmd.Obtain(rareRelic, base.Owner);
	}

	public override async Task AfterRoomEntered(MegaCrit.Sts2.Core.Rooms.AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (room.RoomType == MegaCrit.Sts2.Core.Rooms.RoomType.Treasure)
		{
			Flash();
			await CreatureCmd.GainMaxHp(base.Owner.Creature, base.DynamicVars["BonusMaxHp"].BaseValue);
			await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["BonusHeal"].BaseValue);
		}
	}
}
