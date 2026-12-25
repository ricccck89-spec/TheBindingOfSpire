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

public class BrotherBobby : RelicModel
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
		IsaacAttackVfx.PlayFamiliarTearShot(base.Owner.Creature, target, "BrotherBobbyFamiliar", new Color(0.62f, 0.86f, 1.0f, 0.96f), scale: 1.85f);
		await CreatureCmd.Damage(choiceContext, target, 4m, ValueProp.Unpowered, null);
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
