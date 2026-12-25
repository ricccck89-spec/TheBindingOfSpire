using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace BindingOfTheSpire.Relics;

public class RottenBaby : RelicModel
{
	private const int AttacksPerFly = 2;
	private const int MaxFliesPerTurn = 2;

	private int _attacksThisTurn;
	private int _fliesSpawnedThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 150;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<PoisonPower>()
	];

	private Pets.RottenBaby? GetAliveRottenBaby()
	{
		return Owner?.Creature?.Pets
			.Where(pet => pet is { IsAlive: true, Monster: Pets.RottenBaby })
			.Select(pet => (Pets.RottenBaby)pet.Monster!)
			.FirstOrDefault();
	}

	public override async Task BeforeCombatStart()
	{
		_attacksThisTurn = 0;
		_fliesSpawnedThisTurn = 0;

		Creature pet = await PlayerCmd.AddPet<Pets.RottenBaby>(Owner);
		if (pet.Monster is Pets.RottenBaby baby)
		{
			baby.relic = this;
		}
		await pet.Monster.AfterAddedToRoom();
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == Owner.Creature.Side)
		{
			_attacksThisTurn = 0;
			_fliesSpawnedThisTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (cardPlay?.Card?.Owner != Owner || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		if (_fliesSpawnedThisTurn >= MaxFliesPerTurn)
		{
			return;
		}

		Pets.RottenBaby? baby = GetAliveRottenBaby();
		if (baby == null)
		{
			return;
		}

		_attacksThisTurn++;
		if (_attacksThisTurn < AttacksPerFly)
		{
			return;
		}

		_attacksThisTurn = 0;
		_fliesSpawnedThisTurn++;
		Flash();
		await baby.SpawnFlyAsync();
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side != Owner.Creature.Side || _fliesSpawnedThisTurn > 0)
		{
			return;
		}

		Pets.RottenBaby? baby = GetAliveRottenBaby();
		if (baby == null)
		{
			return;
		}

		_fliesSpawnedThisTurn++;
		Flash();
		await baby.SpawnFlyAsync();
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_attacksThisTurn = 0;
		_fliesSpawnedThisTurn = 0;
		return Task.CompletedTask;
	}
}
