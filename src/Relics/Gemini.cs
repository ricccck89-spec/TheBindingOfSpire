using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Gemini : RelicModel
{
	public override RelicRarity Rarity => RelicRarity.Common;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(10m, ValueProp.Unpowered)
	};

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null)
		{
			return;
		}
		Creature? target = combatState.HittableEnemies
			.Where((Creature e) => e.IsAlive)
			.OrderBy((Creature e) => e.CurrentHp)
			.FirstOrDefault();
		if (target == null)
		{
			return;
		}

		bool belowHalf = target.MaxHp > 0 && target.CurrentHp * 2 < target.MaxHp;
		Flash(new Creature[] { target });
		IsaacAttackVfx.PlayGeminiStrike(base.Owner?.Creature, target, belowHalf);
		await CreatureCmd.Damage(choiceContext, target, base.DynamicVars.Damage, base.Owner.Creature);
		if (belowHalf && target.IsAlive)
		{
			await CreatureCmd.Damage(choiceContext, target, base.DynamicVars.Damage, base.Owner.Creature);
		}
	}
}
