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

public class Lachryphagy : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Rare;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	private bool _busy;
	public override async Task AfterCardPlayed(PlayerChoiceContext c, CardPlay cp)
	{ if (_busy || !CombatManager.Instance.IsInProgress || cp?.Card?.Owner != base.Owner || cp.Card.Type != CardType.Attack) return; var cs = base.Owner?.Creature?.CombatState; if (cs == null) return; _busy = true; try { Flash(); IsaacAttackVfx.PlayTearSplitBurst((cp.Target != null && cp.Target.IsEnemy && cp.Target.IsAlive) ? cp.Target : cs.HittableEnemies.FirstOrDefault(x => x.IsAlive), new Godot.Color(1.0f, 0.28f, 0.28f, 1f), detonatorSfx: true); for (int i = 0; i < 2; i++) { var t = (cp.Target != null && cp.Target.IsEnemy && cp.Target.IsAlive) ? cp.Target : cs.HittableEnemies.FirstOrDefault(x => x.IsAlive); if (t == null) break; await CreatureCmd.Damage(c, t, 3m, ValueProp.Unpowered, null); } } finally { _busy = false; } }
}
