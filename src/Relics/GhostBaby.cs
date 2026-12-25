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
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GhostBaby : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Uncommon;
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
		IsaacAttackVfx.PlayFamiliarTearShot(base.Owner.Creature, target, "GhostBabyFamiliar", new Color(0.84f, 0.92f, 1.0f, 0.72f), scale: 1.95f);
		await CreatureCmd.Damage(choiceContext, target, 4m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
