using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;

using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class CeremonialRobes : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("SoulHearts", 15m),
		new PowerVar<StrengthPower>(2m)
	};

	public override async Task AfterObtained()
	{
		Flash(); RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_UNHOLY, 0.58f);
		await SoulShieldCommand.GainSoulHeart(base.Owner, base.DynamicVars["SoulHearts"].IntValue);
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), base.Owner.Creature, base.DynamicVars.Strength.BaseValue, base.Owner.Creature, null);
	}
}
