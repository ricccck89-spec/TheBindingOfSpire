using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class PlumFlute : IChargeableRelic, IClickableRelic
{
	private int _pendingGiftDrawNextTurn;

	public override RelicRarity Rarity => RelicRarity.Common;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.Self;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(3m),
		new IntVar("PetHp", BabyPlumPet.InitialHp),
		new IntVar("GiftHeal", 3m),
		new IntVar("GiftDraw", 1m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<WeakPower>()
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

	public PlumFlute()
	{
		_currentCharge = 3;
	}

	internal static void QueuePartingGiftDraw(Player owner, int extraCards)
	{
		if (owner == null || extraCards <= 0)
		{
			return;
		}
		PlumFlute? flute = owner.Relics.OfType<PlumFlute>().FirstOrDefault();
		if (flute != null)
		{
			flute._pendingGiftDrawNextTurn += extraCards;
			flute.Flash();
		}
	}

	public override Task BeforeCombatStart()
	{
		_pendingGiftDrawNextTurn = 0;
		return Task.CompletedTask;
	}

	public override decimal ModifyHandDraw(Player player, decimal cardsToDraw)
	{
		if (player != Owner || _pendingGiftDrawNextTurn <= 0)
		{
			return cardsToDraw;
		}
		return cardsToDraw + _pendingGiftDrawNextTurn;
	}

	public override Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player == Owner && _pendingGiftDrawNextTurn > 0)
		{
			_pendingGiftDrawNextTurn = 0;
		}
		return Task.CompletedTask;
	}

	public override async Task AfterCombatEnd(CombatRoom room)
	{
		_pendingGiftDrawNextTurn = 0;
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
		AudioPlaybackService.Instance.PlaySound(AudioClipIds.RELIC_PLUM_FLUTE, 1f);
		Creature pet = await PlayerCmd.AddPet<BabyPlumPet>(Owner);
		await pet.Monster.AfterAddedToRoom();
	}
}
