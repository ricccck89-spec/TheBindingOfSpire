using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class SpiritOfTheNight : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("FlightAmount", 2m),
		new PowerVar<StrengthPower>(1m)
	};

	protected override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[] { HoverTipFactory.FromPower<FlightPower>() };

	public override async Task BeforeCombatStart()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_BLACK_HEART_BURST, 0.56f);
		BlockingPlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
		await PowerCmd.Apply<FlightPower>(ctx, base.Owner.Creature, base.DynamicVars["FlightAmount"].BaseValue, base.Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(ctx, base.Owner.Creature, base.DynamicVars.Strength.BaseValue, base.Owner.Creature, null);
	}
}
