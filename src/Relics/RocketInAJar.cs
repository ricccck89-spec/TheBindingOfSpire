using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Relics;

public class RocketInAJar : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_ROCKET_LAUNCH, 0.65f);
		BombCmd.AddBombs(base.Owner, 5);
		return Task.CompletedTask;
	}
}
