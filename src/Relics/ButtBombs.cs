using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class ButtBombs : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx("pill_fart_mega.wav", 0.58f);
		BombCmd.AddBombs(base.Owner, 5);
		return Task.CompletedTask;
	}
}
