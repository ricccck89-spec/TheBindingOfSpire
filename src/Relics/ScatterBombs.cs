using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class ScatterBombs : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.58f, 1.25f);
		BombCmd.AddBombs(base.Owner, 5);
		return Task.CompletedTask;
	}
}
