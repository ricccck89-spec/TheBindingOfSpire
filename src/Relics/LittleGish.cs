using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class LittleGish : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;
	public override string PackedIconPath => BigIconPath;
	protected override string PackedIconOutlinePath => BigIconPath;

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || !CombatManager.Instance.IsInProgress) return;
		var cs = base.Owner?.Creature?.CombatState;
		if (cs == null) return;
		var alive = cs.HittableEnemies.Where(x => x.IsAlive).ToList();
		if (alive.Count == 0) return;

		Creature target = alive[base.Owner!.RunState.Rng.CombatTargets.NextInt(alive.Count)];
		Flash(new[] { target });
		IsaacAttackVfx.PlayFamiliarTearShot(base.Owner.Creature, target, "LittleGishFamiliar", new Color(0.28f, 0.28f, 0.34f, 0.98f), scale: 1.95f);
		await CreatureCmd.Damage(choiceContext, target, 3m, ValueProp.Unpowered, null);
		if (target.IsAlive && base.Owner.RunState.Rng.CombatTargets.NextInt(2) == 0)
		{
			await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m, base.Owner.Creature, null);
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
