using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class Aquarius : RelicModel
{
	private int _cardsPlayedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Uncommon;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => CombatManager.Instance?.IsInProgress == true;

	public override int DisplayAmount => _cardsPlayedThisTurn;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("DamagePerCard", 2m)
	};

	public override Task BeforeCombatStart()
	{
		_cardsPlayedThisTurn = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			_cardsPlayedThisTurn = 0;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (CombatManager.Instance.IsInProgress && cardPlay?.Card?.Owner == base.Owner)
		{
			_cardsPlayedThisTurn++;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player || _cardsPlayedThisTurn <= 0)
		{
			return;
		}
		ICombatState? combatState = base.Owner?.Creature?.CombatState;
		if (combatState == null || combatState.HittableEnemies.Count == 0)
		{
			return;
		}

		int dmg = _cardsPlayedThisTurn * base.DynamicVars["DamagePerCard"].IntValue;
		_cardsPlayedThisTurn = 0;
		InvokeDisplayAmountChanged();
		Flash();
		await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies.ToList(), new DamageVar(dmg, ValueProp.Unpowered), base.Owner.Creature);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_cardsPlayedThisTurn = 0;
		InvokeDisplayAmountChanged();
		return Task.CompletedTask;
	}
}
