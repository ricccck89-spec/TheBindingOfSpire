using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class BombBag : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.52f);
		BombCmd.AddBombs(base.Owner, 2);
		return Task.CompletedTask;
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		Flash();
		BombCmd.AddBombs(base.Owner, 1);
		return base.AfterCombatVictory(room);
	}
}
