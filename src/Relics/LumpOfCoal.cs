using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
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

public class LumpOfCoal : RelicModel
{
	private int _cardsPlayedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override string PackedIconPath => BigIconPath;

	protected override string PackedIconOutlinePath => BigIconPath;

	public override bool ShowCounter => CombatManager.Instance?.IsInProgress == true && CurrentBonus > 0;

	public override int DisplayAmount => CurrentBonus;

	private int CurrentBonus => Math.Min(
		base.DynamicVars["MaxBonus"].IntValue,
		_cardsPlayedThisTurn * base.DynamicVars["BonusPerCard"].IntValue);

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new IntVar("BonusPerCard", 2m),
		new IntVar("MaxBonus", 16m)
	};

	public override Task BeforeCombatStart()
	{
		ResetCounter();
		return Task.CompletedTask;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == base.Owner)
		{
			ResetCounter();
		}
		return Task.CompletedTask;
	}

	public override Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (CombatManager.Instance.IsInProgress && cardPlay?.Card?.Owner == base.Owner && cardPlay.IsFirstInSeries)
		{
			_cardsPlayedThisTurn++;
			base.Status = CurrentBonus > 0 ? RelicStatus.Active : RelicStatus.Normal;
			InvokeDisplayAmountChanged();
		}
		return Task.CompletedTask;
	}

	public override decimal ModifyDamageAdditive(Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
	{
		if (dealer != base.Owner?.Creature || props.HasFlag(ValueProp.Unpowered) || cardSource?.Type != CardType.Attack)
		{
			return 0m;
		}
		return CurrentBonus;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetCounter();
		return Task.CompletedTask;
	}

	private void ResetCounter()
	{
		_cardsPlayedThisTurn = 0;
		base.Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}
}
