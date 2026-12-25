using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class TheCompass : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Shop;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusGold", 20m),
		new IntVar("BonusSoul", 4m)
	};

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		await base.AfterRoomEntered(room);
		if (base.Owner == null)
		{
			return;
		}
		if (room.RoomType == RoomType.Shop || room.RoomType == RoomType.Treasure)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_PENNY_PICKUP, 0.58f);
			await PlayerCmd.GainGold(base.DynamicVars["BonusGold"].BaseValue, base.Owner);
		}
		else if (room.RoomType == RoomType.RestSite)
		{
			Flash();
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.55f);
			await SoulShieldCommand.GainSoulHeart(base.Owner, (int)base.DynamicVars["BonusSoul"].BaseValue);
		}
	}
}
