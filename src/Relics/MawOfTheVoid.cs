using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class MawOfTheVoid : RelicModel
{
	private int _attacksThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override int DisplayAmount => _attacksThisTurn;

	public override bool ShowCounter => _attacksThisTurn > 0;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unblockable | ValueProp.Unpowered),
		new IntVar("HealAmount", 3m)
	};

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_attacksThisTurn = 0;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (CombatManager.Instance.IsInProgress && cardPlay?.Card?.Owner == base.Owner && cardPlay.Card.Type == CardType.Attack)
		{
			_attacksThisTurn++;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || _attacksThisTurn < 3 || !CombatManager.Instance.IsInProgress)
		{
			return;
		}
		List<Creature> enemies = base.Owner?.Creature?.CombatState?.HittableEnemies.Where((Creature e) => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return;
		}
		Flash();
		IsaacAttackVfx.PlayMawOfTheVoidRing(base.Owner.Creature);
		foreach (Creature enemy in enemies)
		{
			if (enemy.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, enemy, base.DynamicVars.Damage.BaseValue, ValueProp.Unblockable | ValueProp.Unpowered, null);
			}
		}
		await CreatureCmd.Heal(base.Owner.Creature, base.DynamicVars["HealAmount"].BaseValue);
	}
}
