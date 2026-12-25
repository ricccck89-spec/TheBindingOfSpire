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

public class RainbowBaby : RelicModel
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
		int roll = base.Owner.RunState.Rng.CombatTargets.NextInt(3);
		Color tint = roll switch
		{
			0 => new Color(0.42f, 0.95f, 0.42f, 0.96f),
			1 => new Color(0.55f, 0.72f, 1.0f, 0.96f),
			_ => new Color(1.0f, 0.45f, 0.72f, 0.96f)
		};
		Flash(new[] { target });
		IsaacAttackVfx.PlayFamiliarTearShot(base.Owner.Creature, target, "RainbowBabyFamiliar", tint, scale: 1.95f);
		await CreatureCmd.Damage(choiceContext, target, 4m, ValueProp.Unpowered, null);
		if (target.IsAlive)
		{
			if (roll == 0)
				await PowerCmd.Apply<PoisonPower>(choiceContext, target, 2m, base.Owner.Creature, null);
			else if (roll == 1)
				await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m, base.Owner.Creature, null);
			else
				await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1m, base.Owner.Creature, null);
		}
		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}
	}
}
