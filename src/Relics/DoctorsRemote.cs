using System;
using System.Collections.Generic;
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
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Actions;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.DynamicVars;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class DoctorsRemote : IChargeableRelic, IClickableRelic
{
	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool HasUponPickupEffect => true;

	public GameActionType GameActionType => GameActionType.CombatPlayPhaseOnly;

	public TargetType TargetType => TargetType.AnyEnemy;

	public override int DisplayAmount => _currentCharge;

	public bool Activated => _currentCharge >= DynamicVars["Charge"].BaseValue;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new RelicChargeVar(3m),
		new DamageVar(AirstrikeTargetPower.DefaultBaseDamage, ValueProp.Unpowered),
		new IntVar("HitBonus", AirstrikeTargetPower.HitBonusAmount),
		new IntVar("MaxBonus", AirstrikeTargetPower.MaxBonusAmount),
		new IntVar("Bombs", 2m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<AirstrikeTargetPower>()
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

	public DoctorsRemote()
	{
		_currentCharge = 3;
	}

	public override Task AfterObtained()
	{
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_BOMB_FUSE, 0.58f);
		BombCmd.AddBombs(Owner, DynamicVars["Bombs"].IntValue);
		return Task.CompletedTask;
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

		GameActionPlayerChoiceContext actionContext = (GameActionPlayerChoiceContext)playerChoiceContext;
		ActivateRelicCmdAction clickAction = (ActivateRelicCmdAction)actionContext.Action;
		Creature? target = clickAction.TargetCreature;
		if (target == null || !target.IsMonster || !target.IsAlive)
		{
			return;
		}

		ConsumeCharge();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_DRSREMOTE_WARNING, 0.72f);

		AirstrikeTargetPower beacon = (AirstrikeTargetPower)ModelDb.Power<AirstrikeTargetPower>().ToMutable();
		beacon.SourcePlayer = Owner;
		beacon.BaseDamage = DynamicVars.Damage.IntValue;
		beacon.BonusDamage = 0;

		await PowerCmd.Apply(
			playerChoiceContext,
			beacon,
			target,
			DynamicVars.Damage.BaseValue,
			Owner.Creature,
			null);
	}
}
