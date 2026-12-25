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

public class SacrificialDagger : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeCombatStart()
	{
		Flash();
		IsaacAttackVfx.PlayFamiliarDaggerSlash(base.Owner?.Creature, "SacDaggerFamiliar");
		IsaacAttackVfx.PlayBloodSplash(base.Owner?.Creature);
		var ctx = new BlockingPlayerChoiceContext();
		await PowerCmd.Apply<ThornsPower>(ctx, base.Owner.Creature, 4m, base.Owner.Creature, null);
		await PowerCmd.Apply<StrengthPower>(ctx, base.Owner.Creature, 1m, base.Owner.Creature, null);
	}
}
