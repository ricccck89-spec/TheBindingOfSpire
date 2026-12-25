using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Relics;

public class PunchingBag : RelicModel
{
	public const int BagMaxHp = 35;

	private int _displayHp = BagMaxHp;
	private bool _drewCardThisRound;
	private bool _bonusDrawNextTurn;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _displayHp;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>()
	];

	public override async Task BeforeCombatStart()
	{
		_displayHp = BagMaxHp;
		_drewCardThisRound = false;
		_bonusDrawNextTurn = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();

		Creature pet = await PlayerCmd.AddPet<Pets.PunchingBag>(Owner);
		if (pet.Monster is Pets.PunchingBag bag)
		{
			bag.relic = this;
		}
		await pet.Monster.AfterAddedToRoom();
	}

	public override decimal ModifyHpLostAfterOsty(
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		DamagePreviewTiming timing)
	{
		if (target != null
			&& target.PetOwner == Owner
			&& target.Monster is Pets.PunchingBag
			&& amount > 0m)
		{
			return Math.Floor(amount * 0.75m);
		}

		return amount;
	}

	public override async Task AfterDamageReceived(
		PlayerChoiceContext choiceContext,
		Creature target,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (target == null || target.PetOwner != Owner || target.Monster is not Pets.PunchingBag)
		{
			return;
		}

		_displayHp = Math.Max(0, target.CurrentHp);
		InvokeDisplayAmountChanged();

		if (result.TotalDamage <= 0)
		{
			return;
		}

		Flash();
		if (dealer != null && dealer.IsEnemy && dealer.IsAlive)
		{
			await PowerCmd.Apply<WeakPower>(choiceContext, dealer, 1m, target, null);
		}

		if (!_drewCardThisRound && Owner.Creature.IsAlive)
		{
			_drewCardThisRound = true;
			if (Owner.Creature.CombatState?.CurrentSide == CombatSide.Player)
			{
				await CardPileCmd.Draw(choiceContext, 1m, Owner);
			}
			else
			{
				_bonusDrawNextTurn = true;
			}
		}
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		return (player == Owner && _bonusDrawNextTurn) ? count + 1m : count;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner)
		{
			_bonusDrawNextTurn = false;
			_drewCardThisRound = false;
		}
		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		ResetForNextCombat();
		return Task.CompletedTask;
	}

	public void OnBagBroken()
	{
		_displayHp = 0;
		Status = RelicStatus.Disabled;
		InvokeDisplayAmountChanged();
	}

	public void ResetForNextCombat()
	{
		_displayHp = BagMaxHp;
		_drewCardThisRound = false;
		_bonusDrawNextTurn = false;
		Status = RelicStatus.Normal;
		InvokeDisplayAmountChanged();
	}

	public void refreshCounter() => InvokeDisplayAmountChanged();
}
