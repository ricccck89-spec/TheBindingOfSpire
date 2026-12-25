using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Cards;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Sulfur : IChargeableRelic, IClickableRelic
{
	public const int FirstUseCost = 1;
	public const int FirstUseBurn = 3;
	public const int EvolvedUseCost = 0;
	public const int EvolvedDamageBonus = 2; // 3 -> 5
	public const int EvolvedRepeatBonus = 3; // 9 -> 12
	public const int EvolvedBurn = 6;

	private sealed class SulfurBurnEntry
	{
		public int BurnStacks { get; init; }
		public HashSet<Creature> BurnedTargets { get; } = [];
	}

	private static readonly ConditionalWeakTable<CardModel, SulfurBurnEntry> CardBurnEntries = new();

	private int _usesThisCombat;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 200;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(2m),
		new PowerVar<BurnPower>(FirstUseBurn),
		new IntVar("MegaBurn", EvolvedBurn)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromCard<BrimstoneCard>(),
		HoverTipFactory.FromPower<BurnPower>()
	];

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

	public Sulfur()
	{
		_currentCharge = 2;
	}

	public override Task BeforeCombatStart()
	{
		_usesThisCombat = 0;
		return Task.CompletedTask;
	}

	public override async Task AfterDamageGiven(
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (dealer != Owner?.Creature
			|| cardSource == null
			|| target == null
			|| !target.IsEnemy
			|| !target.IsAlive
			|| result.TotalDamage <= 0)
		{
			return;
		}

		if (!CardBurnEntries.TryGetValue(cardSource, out SulfurBurnEntry? entry) || entry.BurnStacks <= 0)
		{
			return;
		}

		if (!entry.BurnedTargets.Add(target))
		{
			return;
		}

		Flash();
		await PowerCmd.Apply<BurnPower>(choiceContext, target, entry.BurnStacks, Owner.Creature, null);
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		_usesThisCombat = 0;
		await base.AfterCombatEnd(room);
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || !Activated)
		{
			return;
		}

		ConsumeCharge();
		_usesThisCombat++;

		BrimstoneCard brimstone = Owner.Creature.CombatState.CreateCard<BrimstoneCard>(Owner);
		if (_usesThisCombat >= 2)
		{
			// 2nd+ activation in the same combat: Mega Brimstone (0-cost, 5x12, applies 6 Burn)
			brimstone.EnergyCost.SetThisTurn(EvolvedUseCost);
			brimstone.DynamicVars.Damage.UpgradeValueBy(EvolvedDamageBonus);
			brimstone.DynamicVars.Repeat.UpgradeValueBy(EvolvedRepeatBonus);
			CardBurnEntries.AddOrUpdate(brimstone, new SulfurBurnEntry { BurnStacks = EvolvedBurn });
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_HERETIC_BRIMSTONE_BIG, 0.72f);
		}
		else
		{
			// 1st activation in combat: 1-cost this turn Brimstone (applies 3 Burn)
			brimstone.EnergyCost.SetThisTurn(FirstUseCost);
			CardBurnEntries.AddOrUpdate(brimstone, new SulfurBurnEntry { BurnStacks = FirstUseBurn });
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DEVIL_CARD, 0.72f);
		}

		await CardPileCmd.Add(brimstone, Owner.PlayerCombatState.Hand);
	}
}
