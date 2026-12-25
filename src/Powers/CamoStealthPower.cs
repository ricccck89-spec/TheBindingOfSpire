using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Powers;

/// <summary>
/// Camo Undies stealth state: reduces incoming enemy attack damage by 75%, draws +1 card each turn,
/// doubles the damage of the first Attack played to break stealth, then applies 2 Weak to all enemies
/// and grants +1 Energy and +1 card draw.
/// </summary>
public class CamoStealthPower : PowerModel
{
	public const decimal DamageTakenMultiplier = 0.25m;
	public const decimal AmbushMultiplier = 2.0m;
	public const decimal AmbushWeakStacks = 2m;

	private static readonly Color StealthTint = new Color(0.72f, 0.86f, 0.72f, 0.55f);

	private CardModel? _breakingAttackCard;
	private bool _hasBrokenStealth;

	public override PowerType Type => PowerType.Buff;

	public override PowerStackType StackType => PowerStackType.Counter;

	public override bool ShouldScaleInMultiplayer => false;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<WeakPower>(AmbushWeakStacks),
		new EnergyVar(1),
		new CardsVar(1)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.ForEnergy(this)
	];

	public override Task AfterApplied(Creature? applier, CardModel? cardSource)
	{
		_breakingAttackCard = null;
		_hasBrokenStealth = false;
		ApplyStealthVisual(Owner, active: true);
		return Task.CompletedTask;
	}

	public override Task AfterRemoved(Creature oldOwner)
	{
		ApplyStealthVisual(oldOwner, active: false);
		return Task.CompletedTask;
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		return player == Owner?.Player ? count + 1m : count;
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (Owner == null)
		{
			return 1m;
		}

		// Incoming enemy attack damage reduced by 75%.
		if (target == Owner && dealer != null && dealer != Owner && props.IsPoweredAttack())
		{
			return DamageTakenMultiplier;
		}

		// Outgoing ambush Attack card deals 2x damage (including live hand preview).
		if (!_hasBrokenStealth
			&& dealer == Owner
			&& !props.HasFlag(ValueProp.Unpowered)
			&& cardSource?.Type == CardType.Attack
			&& (_breakingAttackCard == null || _breakingAttackCard == cardSource))
		{
			return AmbushMultiplier;
		}

		return 1m;
	}

	public override Task BeforeCardPlayed(CardPlay cardPlay)
	{
		if (!_hasBrokenStealth
			&& _breakingAttackCard == null
			&& cardPlay?.Card?.Owner == Owner?.Player
			&& cardPlay.Card.Type == CardType.Attack)
		{
			_breakingAttackCard = cardPlay.Card;
		}

		return Task.CompletedTask;
	}

	public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
	{
		if (_hasBrokenStealth
			|| Owner == null
			|| Owner.Player == null
			|| !CombatManager.Instance.IsInProgress
			|| cardPlay?.Card?.Owner != Owner.Player
			|| cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}

		if (_breakingAttackCard != null && cardPlay.Card != _breakingAttackCard)
		{
			return;
		}

		_hasBrokenStealth = true;
		_breakingAttackCard = null;
		Player ownerPlayer = Owner.Player;
		Creature ownerCreature = Owner;
		ICombatState? combatState = ownerCreature.CombatState;

		Flash();
		await PowerCmd.Remove(this);

		if (combatState != null)
		{
			List<Creature> aliveEnemies = combatState.HittableEnemies.Where(enemy => enemy.IsAlive).ToList();
			if (aliveEnemies.Count > 0)
			{
				await PowerCmd.Apply<WeakPower>(context, aliveEnemies, AmbushWeakStacks, ownerCreature, null);
			}
		}

		if (ownerCreature.IsAlive)
		{
			await PlayerCmd.GainEnergy(1m, ownerPlayer);
			await CardPileCmd.Draw(context, 1m, ownerPlayer);
		}
	}

	public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (side == CombatSide.Enemy && !_hasBrokenStealth && Owner != null && Owner.Powers.Contains(this))
		{
			await PowerCmd.Decrement(this);
		}
	}

	private static void ApplyStealthVisual(Creature? creature, bool active)
	{
		if (creature == null || TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}

		NCreature? node = NCombatRoom.Instance?.GetCreatureNode(creature);
		if (node != null && GodotObject.IsInstanceValid(node) && node.Visuals != null && GodotObject.IsInstanceValid(node.Visuals))
		{
			node.Visuals.Modulate = active ? StealthTint : Colors.White;
		}
	}
}
