using System.Threading.Tasks;
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Pluto : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.POWER_UP_SPEWER, 0.56f, 1.35f);
		CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_TEAR_BLOCK, 0.52f, 1.28f);
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		await PowerCmd.Apply<DexterityPower>(ctx, base.Owner.Creature, 3m, base.Owner.Creature, null);
		await CreatureCmd.GainBlock(base.Owner.Creature, 6m, ValueProp.Unpowered, null);
		CharacterCostumeOverlay.RefreshPlayerVisuals(base.Owner);
	}
}
