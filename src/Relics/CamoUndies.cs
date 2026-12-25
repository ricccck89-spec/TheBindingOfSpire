using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Relics;

public class CamoUndies : RelicModel
{
	private bool _attackPlayedThisTurn;
	private bool _reStealthUsed;

	public override RelicRarity Rarity => RelicRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<CamoStealthPower>(2m),
		new PowerVar<WeakPower>(CamoStealthPower.AmbushWeakStacks),
		new EnergyVar(1),
		new CardsVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<CamoStealthPower>(),
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.ForEnergy(this)
	];

	public override async Task BeforeCombatStart()
	{
		_attackPlayedThisTurn = false;
		_reStealthUsed = false;
		Status = RelicStatus.Active;
		Flash();
		await PowerCmd.Apply<CamoStealthPower>(
			new ThrowingPlayerChoiceContext(),
			Owner.Creature,
			DynamicVars["CamoStealthPower"].BaseValue,
			Owner.Creature,
			null);
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_attackPlayedThisTurn = false;
		}

		return Task.CompletedTask;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner == Owner
			&& CombatManager.Instance.IsInProgress
			&& cardPlay.Card.Type == CardType.Attack)
		{
			_attackPlayedThisTurn = true;
		}

		return Task.CompletedTask;
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> _)
	{
		if (side != CombatSide.Player
			|| _attackPlayedThisTurn
			|| _reStealthUsed
			|| Owner?.Creature == null
			|| !Owner.Creature.IsAlive
			|| Owner.Creature.HasPower<CamoStealthPower>())
		{
			return;
		}

		_reStealthUsed = true;
		Status = RelicStatus.Normal;
		Flash();
		await PowerCmd.Apply<CamoStealthPower>(choiceContext, Owner.Creature, 1m, Owner.Creature, null);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_attackPlayedThisTurn = false;
		_reStealthUsed = false;
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}
}
