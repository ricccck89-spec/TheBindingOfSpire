using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class MagicMushroom : RelicModel
{
	private const float MushroomScale = 1.4f;
	private const decimal AttackDamageMultiplier = 1.35m;

	private bool _firstTurnEnergyPending;

	public override RelicRarity Rarity => RelicRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new MaxHpVar(8m),
		new IntVar("Luck", 1m),
		new PowerVar<StrengthPower>(1m),
		new PowerVar<DexterityPower>(1m),
		new EnergyVar(1),
		new CardsVar(1),
		new IntVar("DamagePercent", 135m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>(),
		HoverTipFactory.ForEnergy(this)
	];

	public override async Task AfterObtained()
	{
		Flash();
		ApplyVisualScale();
		RelicPresentationHelper.PlayPckSfx(AudioClipIds.POWER_UP_SPEWER, 0.7f);
		await CreatureCmd.GainMaxHp(Owner.Creature, DynamicVars.MaxHp.BaseValue);
		await CreatureCmd.Heal(Owner.Creature, Owner.Creature.MaxHp);
		LuckService.AddLuck(Owner, DynamicVars["Luck"].IntValue);
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		ApplyVisualScale();
		return Task.CompletedTask;
	}

	public override async Task BeforeCombatStart()
	{
		_firstTurnEnergyPending = true;
		ApplyVisualScale();
		Flash([Owner.Creature]);

		Creature playerCreature = Owner.Creature;
		var choiceContext = new ThrowingPlayerChoiceContext();
		await PowerCmd.Apply<StrengthPower>(choiceContext, playerCreature, DynamicVars.Strength.BaseValue, playerCreature, null);
		await PowerCmd.Apply<DexterityPower>(choiceContext, playerCreature, DynamicVars.Dexterity.BaseValue, playerCreature, null);
	}

	public override Task AfterSideTurnStart(CombatSide side, IReadOnlyList<Creature> participants, ICombatState combatState)
	{
		if (side == CombatSide.Player && combatState?.RoundNumber == 1)
		{
			ApplyVisualScale();
		}

		return Task.CompletedTask;
	}

	public override async Task AfterEnergyReset(Player player)
	{
		if (player == Owner && _firstTurnEnergyPending)
		{
			_firstTurnEnergyPending = false;
			await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
		}
	}

	public override decimal ModifyHandDraw(Player player, decimal count)
	{
		if (player == Owner && player.Creature.CombatState?.RoundNumber == 1)
		{
			return count + DynamicVars.Cards.IntValue;
		}

		return count;
	}

	public override decimal ModifyDamageMultiplicative(
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource,
		CardPlay? cardPlay)
	{
		if (dealer != Owner?.Creature
			|| props.HasFlag(ValueProp.Unpowered)
			|| cardSource?.Type != CardType.Attack)
		{
			return 1m;
		}

		// Authentic Repentance rule: does not stack multiplicatively with Cricket's Head (1.5x takes precedence).
		if (Owner.Relics.Any(relic => relic is CricketsHead))
		{
			return 1m;
		}

		return AttackDamageMultiplier;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_firstTurnEnergyPending = false;
		return Task.CompletedTask;
	}

	private void ApplyVisualScale()
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive || Owner?.Creature == null)
		{
			return;
		}

		try
		{
			NCreature? node = NCombatRoom.Instance?.GetCreatureNode(Owner.Creature);
			if (node != null && GodotObject.IsInstanceValid(node))
			{
				node.ScaleTo(MushroomScale, 0.0);
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] MagicMushroom.ApplyVisualScale failed: {ex.Message}");
		}
	}
}
