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
using BindingOfTheSpire.UI;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class RoboBaby : RelicModel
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
		CharacterCostumeOverlay.PulseFamiliar(base.Owner, "RoboBabyFamiliar", 1.48f, new Color(1f, 0.45f, 0.45f, 1f), 0.24f);
		IsaacAttackVfx.PlayTechnologyLaser(base.Owner.Creature, target);
		await CreatureCmd.Damage(choiceContext, target, 4m, ValueProp.Unblockable | ValueProp.Unpowered, null);

		var others = cs.HittableEnemies.Where(x => x.IsAlive && x != target).ToList();
		if (others.Count > 0)
		{
			Creature second = others[base.Owner.RunState.Rng.CombatTargets.NextInt(others.Count)];
			IsaacAttackVfx.PlayTechnologyLaser(target, second);
			await CreatureCmd.Damage(choiceContext, second, 4m, ValueProp.Unblockable | ValueProp.Unpowered, null);
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
