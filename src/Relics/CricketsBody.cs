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

public class CricketsBody : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	private bool _busy;
	public override async Task AfterCardPlayed(PlayerChoiceContext c, CardPlay cp)
	{ if (_busy || !CombatManager.Instance.IsInProgress || cp?.Card?.Owner != base.Owner || cp.Card.Type != CardType.Attack) return; var es = base.Owner?.Creature?.CombatState?.HittableEnemies.Where(x => x.IsAlive).ToList(); if (es == null || es.Count == 0) return; _busy = true; try { Flash(); var center = (cp.Target != null && cp.Target.IsEnemy && cp.Target.IsAlive) ? cp.Target : es[0]; IsaacAttackVfx.PlayTearSplitBurst(center, new Godot.Color(0.88f, 0.96f, 1.0f, 1f)); foreach (var e in es) if (e.IsAlive) await CreatureCmd.Damage(c, e, 3m, ValueProp.Unblockable | ValueProp.Unpowered, null); } finally { _busy = false; } }
}
