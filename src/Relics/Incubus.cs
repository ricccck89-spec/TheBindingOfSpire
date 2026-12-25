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

public class Incubus : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Event;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	private bool _busy;
	public override async Task AfterCardPlayed(PlayerChoiceContext c, CardPlay cp)
	{
		if (_busy || !CombatManager.Instance.IsInProgress || cp?.Card?.Owner != base.Owner || cp.Card.Type != CardType.Attack)
		{
			return;
		}
		var cs = base.Owner?.Creature?.CombatState;
		if (cs == null)
		{
			return;
		}
		_busy = true;
		try
		{
			var t = (cp.Target != null && cp.Target.IsEnemy && cp.Target.IsAlive) ? cp.Target : cs.HittableEnemies.FirstOrDefault(x => x.IsAlive);
			if (t == null)
			{
				return;
			}
			Flash();
			IsaacAttackVfx.PlayFamiliarTearShot(base.Owner?.Creature, t, "IncubusFamiliar", new Color(0.95f, 0.22f, 0.30f, 0.98f), scale: 2.1f);
			await CreatureCmd.Damage(c, t, 6m, ValueProp.Unpowered, null);
		}
		finally
		{
			_busy = false;
		}
	}
}
