using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class Luna : RelicModel
{
	private const int MaxMoonlight = 4;
	private const int SoulHeartGrant = 4;
	private const decimal FullMoonBlock = 4m;

	private int _counter;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _counter;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("SoulHeart", SoulHeartGrant),
		new BlockVar(FullMoonBlock, ValueProp.Unpowered)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<DexterityPower>()
	];

	[SavedProperty]
	public int Counter
	{
		get => _counter;
		set
		{
			AssertMutable();
			_counter = Math.Clamp(value, 0, MaxMoonlight);
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task AfterRoomEntered(AbstractRoom room)
	{
		if (Owner?.Creature == null || Owner.Creature.IsDead)
		{
			return;
		}

		int gain = ResolveNonCombatGain(Owner.RunState?.CurrentMapPoint?.PointType, room.RoomType);
		if (gain <= 0)
		{
			return;
		}

		Flash();
		await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["SoulHeart"].IntValue);
		Counter = Math.Min(MaxMoonlight, _counter + gain);
	}

	public override async Task BeforeCombatStart()
	{
		Status = RelicStatus.Normal;
		if (_counter <= 0)
		{
			return;
		}

		Flash([Owner.Creature]);
		await PowerCmd.Apply<DexterityPower>(
			new ThrowingPlayerChoiceContext(),
			Owner.Creature,
			_counter,
			Owner.Creature,
			null);
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		bool isFullMoon = Owner.Creature.CombatState is { RoundNumber: > 0 } cs && cs.RoundNumber % 2 == 0;
		Status = isFullMoon ? RelicStatus.Active : RelicStatus.Normal;

		if (!isFullMoon)
		{
			return;
		}

		Flash();
		IsaacAttackVfx.PlayFamiliarAuraPulse(
			Owner.Creature,
			"LunaFullMoon",
			new Color(0.60f, 0.80f, 1.0f, 0.65f),
			maxScale: 2.5f,
			duration: 0.40f,
			AudioClipIds.RELIC_HOLY,
			0.45f);
		await CardPileCmd.Draw(choiceContext, 1m, Owner);
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
	}

	public override Task AfterCombatVictory(CombatRoom room)
	{
		if (room.RoomType == RoomType.Boss)
		{
			Counter = 0;
		}

		return Task.CompletedTask;
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		Status = RelicStatus.Normal;
		return Task.CompletedTask;
	}

	public override Task AfterActEntered()
	{
		Counter = 0;
		return Task.CompletedTask;
	}

	private static int ResolveNonCombatGain(MapPointType? pointType, RoomType roomType)
	{
		if (pointType.HasValue)
		{
			return pointType.Value switch
			{
				MapPointType.Unknown => 2,
				MapPointType.Shop => 1,
				MapPointType.RestSite => 1,
				MapPointType.Treasure => 1,
				_ => 0
			};
		}

		return roomType switch
		{
			RoomType.Event => 2,
			RoomType.Shop => 1,
			RoomType.RestSite => 1,
			RoomType.Treasure => 1,
			_ => 0
		};
	}
}
