using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Hooks;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class GuppysPaw : RelicModel, IClickableRelic, ISoulShieldGainListener
{
	public const int MaxHpSacrifice = 6;
	public const int SoulHeartGain = 14;
	public const int MaxSoulAffinity = 3;
	public const int CombatBonusEnergy = 1;
	public const int CombatBonusBlock = 6;

	private bool _usedInCurrentRoom;
	private int _soulAffinity;
	private bool _isGrantingOwnSoulHearts;

	public override RelicRarity Rarity => RelicRarity.Event;

	public GameActionType GameActionType => GameActionType.Any;

	public TargetType TargetType => TargetType.Self;

	public override int MerchantCost => 150;

	public override bool ShowCounter => _soulAffinity > 0;

	public override int DisplayAmount => _soulAffinity;

	public bool Activated =>
		!_usedInCurrentRoom
		&& Owner?.Creature != null
		&& Owner.Creature.MaxHp > MaxHpSacrifice;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new HpLossVar(MaxHpSacrifice),
		new IntVar("SoulHeart", SoulHeartGain),
		new IntVar("SoulAffinity", 0m),
		new IntVar("MaxAffinity", MaxSoulAffinity),
		new EnergyVar(CombatBonusEnergy),
		new BlockVar(CombatBonusBlock, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.ForEnergy(this)
	];

	[SavedProperty]
	public int SoulAffinity
	{
		get => _soulAffinity;
		set
		{
			AssertMutable();
			_soulAffinity = Math.Clamp(value, 0, MaxSoulAffinity);
			if (DynamicVars.ContainsKey("SoulAffinity"))
			{
				DynamicVars["SoulAffinity"].BaseValue = _soulAffinity;
			}
			InvokeDisplayAmountChanged();
		}
	}

	public override Task AfterRoomEntered(AbstractRoom room)
	{
		_usedInCurrentRoom = false;
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override Task BeforeCombatStart()
	{
		_usedInCurrentRoom = false;
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public int BeforeGainSoulHeart(Player player, int amount)
	{
		if (player != Owner || _isGrantingOwnSoulHearts || _soulAffinity <= 0 || amount <= 0)
		{
			return amount;
		}
		return amount + _soulAffinity;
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

		_usedInCurrentRoom = true;
		Status = RelicStatus.Disabled;
		Flash();
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.68f);

		await CreatureCmd.SetMaxHp(Owner.Creature, Owner.Creature.MaxHp - DynamicVars.HpLoss.BaseValue);

		_isGrantingOwnSoulHearts = true;
		try
		{
			await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["SoulHeart"].IntValue);
		}
		finally
		{
			_isGrantingOwnSoulHearts = false;
		}

		if (_soulAffinity < MaxSoulAffinity)
		{
			SoulAffinity = _soulAffinity + 1;
		}

		if (CombatManager.Instance.IsInProgress && Owner.Creature.CombatState != null)
		{
			await PlayerCmd.GainEnergy(CombatBonusEnergy, Owner);
			await CreatureCmd.GainBlock(Owner.Creature, CombatBonusBlock, ValueProp.Unpowered, null);
		}
	}
}
