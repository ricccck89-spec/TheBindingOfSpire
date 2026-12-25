using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class OddMushroomLarge : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterObtained()
	{ Flash(); RelicPresentationHelper.PlayPckSfx(AudioClipIds.POWER_UP_SPEWER, 0.52f); await CreatureCmd.GainMaxHp(base.Owner.Creature, 10m); }
	public override async Task BeforeCombatStart()
	{ Flash(); await PowerCmd.Apply<StrengthPower>(new BlockingPlayerChoiceContext(), base.Owner.Creature, 1m, base.Owner.Creature, null); }
}
