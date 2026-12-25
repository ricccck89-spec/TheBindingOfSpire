using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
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
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.TestSupport;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Suits;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GuppysHead : IChargeableRelic, IClickableRelic
{
	private bool _dealtUnblockedDamageThisTurn;

	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int MerchantCost => 150;

	public override int DisplayAmount => _currentCharge;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(1m),
		new IntVar("BaseFlies", 2m),
		new PowerVar<StrengthPower>(3m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	[SavedProperty]
	public override int CurrentCharge
	{
		get => _currentCharge;
		set
		{
			AssertMutable();
			Log.Info($"Saved charge: {value}");
			_currentCharge = (int)Math.Min(value, DynamicVars["Charge"].PreviewValue);
			InvokeDisplayAmountChanged();
		}
	}

	public GuppysHead()
	{
		_currentCharge = 1;
	}

	public override Task BeforeCombatStart()
	{
		_dealtUnblockedDamageThisTurn = false;
		return Task.CompletedTask;
	}

	public override Task BeforeSideTurnStart(
		PlayerChoiceContext choiceContext,
		CombatSide side,
		IReadOnlyList<Creature> participants,
		ICombatState combatState)
	{
		if (side == CombatSide.Player)
		{
			_dealtUnblockedDamageThisTurn = false;
		}
		return Task.CompletedTask;
	}

	public override Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (dealer == Owner?.Creature
			&& target != null
			&& target.Side != Owner.Creature.Side
			&& result.UnblockedDamage > 0)
		{
			_dealtUnblockedDamageThisTurn = true;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		_dealtUnblockedDamageThisTurn = false;
		await base.AfterCombatEnd(room);
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		return Task.CompletedTask;
	}

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_SUMMONSOUND, 0.72f);
		try
		{
			if (!TestMode.IsOn && !NonInteractiveMode.IsActive)
			{
				NCreature? ownerNode = NCombatRoom.Instance?.GetCreatureNode(Owner.Creature);
				if (ownerNode != null && GodotObject.IsInstanceValid(ownerNode))
				{
					RelicPresentationHelper.PlayPoofSmallAtPosition(ownerNode.VfxSpawnPosition, new Color(0.55f, 0.85f, 1.0f, 0.92f), 1.85f);
				}
			}
		}
		catch
		{
		}

		// Swarm Command: grant +3 Strength to all already-active blue flies owned by this player
		List<Creature> existingFlies = Owner.Creature.CombatState?.Allies
			.Where(ally => ally.IsAlive && ally.Monster is Fly && ally.PetOwner == Owner)
			.ToList() ?? [];
		decimal strengthBonus = DynamicVars["StrengthPower"].BaseValue;
		foreach (Creature existingFly in existingFlies)
		{
			await PowerCmd.Apply<StrengthPower>(playerChoiceContext, existingFly, strengthBonus, Owner.Creature, null);
		}

		bool isGuppy = TransformationTracker.IsActive(FelineTransformation.ID, Owner);
		int flyCount = DynamicVars["BaseFlies"].IntValue + (_dealtUnblockedDamageThisTurn || isGuppy ? 1 : 0);
		for (int i = 0; i < flyCount; i++)
		{
			Creature flyPet = await PlayerCmd.AddPet<Fly>(Owner);
			await flyPet.Monster.AfterAddedToRoom();
		}
	}
}
