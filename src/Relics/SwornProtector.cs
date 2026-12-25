using System;
using Godot;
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

public class SwornProtector : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeCombatStart()
	{
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "SwornProtectorFamiliar", new Color(0.85f, 0.95f, 1.0f, 0.68f), maxScale: 2.3f, duration: 0.42f, AudioClipIds.SFX_ANGEL_BLAST_1, 0.44f);
		await CreatureCmd.GainBlock(base.Owner.Creature, 8m, ValueProp.Unpowered, null);
	}
	public override async Task AfterPlayerTurnStart(PlayerChoiceContext c, Player pl)
	{
		if (pl == base.Owner)
		{
			IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "SwornProtectorFamiliar", new Color(0.85f, 0.95f, 1.0f, 0.52f), maxScale: 1.85f, duration: 0.32f);
			await CreatureCmd.GainBlock(base.Owner.Creature, 5m, ValueProp.Unpowered, null);
		}
	}
}
