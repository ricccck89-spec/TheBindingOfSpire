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

public class Seraphim : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.54f);
		await SoulShieldCommand.GainSoulHeart(base.Owner, 8);
	}

	public override async Task BeforeCombatStart()
	{
		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(base.Owner?.Creature, "SeraphimFamiliar", new Color(0.82f, 0.94f, 1.0f, 0.72f), maxScale: 2.5f, duration: 0.46f, AudioClipIds.RELIC_HOLY, 0.46f);
		await PowerCmd.Apply<FlightPower>(new BlockingPlayerChoiceContext(), base.Owner.Creature, 1m, base.Owner.Creature, null);
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		var cs = base.Owner?.Creature?.CombatState;
		if (cs == null)
		{
			return;
		}
		Creature? target = cs.HittableEnemies.Where(x => x.IsAlive).OrderBy(x => x.CurrentHp).FirstOrDefault();
		if (target == null)
		{
			return;
		}

		Flash(new[] { target });
		IsaacAttackVfx.PlayFamiliarTearShot(base.Owner?.Creature, target, "SeraphimFamiliar", new Color(0.75f, 0.92f, 1.0f, 0.98f), scale: 2.15f);
		await CreatureCmd.Damage(choiceContext, target, 6m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
