using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class CrownOfLight : RelicModel
{
	private const int DiamondAttacksPerTurn = 2;

	private static readonly MethodInfo? ReloadRelicMethod =
		AccessTools.Method(typeof(NRelic), "Reload", Type.EmptyTypes);

	private bool _isActive = true;
	private bool _redHpLostSinceLastTurnStart;

	public override RelicRarity Rarity => RelicRarity.Event;

	public override int MerchantCost => 300;

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<CrownOfLightPower>()
	];

	protected override string IconBaseName => _isActive ? "crown_of_light_activated" : "crown_of_light_deactivated";

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("SoulHeart", 16m),
		new BlockVar(4m, ValueProp.Unpowered)
	];

	private static int GetSoulHearts(Player? player)
	{
		if (player == null)
		{
			return 0;
		}

		IsaacPlugin.modSave.SoulHeart.TryGetValue(player.NetId, out int soulHearts);
		return soulHearts;
	}

	private bool MeetsActivationCondition()
	{
		if (Owner?.Creature == null)
		{
			return false;
		}

		return Owner.Creature.CurrentHp >= Owner.Creature.MaxHp || GetSoulHearts(Owner) > 0;
	}

	private void SetActiveVisual(bool active)
	{
		_isActive = active;
		Status = active ? RelicStatus.Active : RelicStatus.Normal;
		ReloadRelicIcon();
	}

	public override async Task AfterObtained()
	{
		Flash();
		await SoulShieldCommand.GainSoulHeart(Owner, DynamicVars["SoulHeart"].IntValue);
		SetActiveVisual(MeetsActivationCondition());
	}

	public override Task BeforeCombatStart()
	{
		_redHpLostSinceLastTurnStart = false;
		SetActiveVisual(MeetsActivationCondition());
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner)
		{
			return;
		}

		if (_redHpLostSinceLastTurnStart)
		{
			_redHpLostSinceLastTurnStart = false;
			SetActiveVisual(false);
			if (Owner.Creature.GetPower<CrownOfLightPower>() is { } existing)
			{
				await PowerCmd.Remove(existing);
			}

			return;
		}

		if (MeetsActivationCondition())
		{
			SetActiveVisual(true);
			Flash();
			if (Owner.Creature.GetPower<CrownOfLightPower>() is { } existing)
			{
				await PowerCmd.Remove(existing);
			}

			await PowerCmd.Apply<CrownOfLightPower>(choiceContext, Owner.Creature, DiamondAttacksPerTurn, Owner.Creature, null);
		}
		else
		{
			SetActiveVisual(false);
		}
	}

	public override async Task BeforeSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> participants)
	{
		if (Owner?.Creature == null
			|| side != Owner.Creature.Side
			|| !_isActive
			|| _redHpLostSinceLastTurnStart)
		{
			return;
		}

		Flash();
		await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue, ValueProp.Unpowered, null);
	}

	public override async Task AfterCurrentHpChanged(Creature creature, decimal delta)
	{
		if (!CombatManager.Instance.IsInProgress || creature != Owner?.Creature || delta >= 0m)
		{
			return;
		}

		_redHpLostSinceLastTurnStart = true;

		if (_isActive)
		{
			Flash();
			SetActiveVisual(false);
			IsaacAttackVfx.PlayFamiliarAuraPulse(
				Owner.Creature,
				"CrownOfLightExtinguish",
				new Color(0.55f, 0.72f, 0.90f, 0.50f),
				maxScale: 2.0f,
				duration: 0.30f,
				AudioClipIds.SFX_HOLY_MANTLE_BREAK,
				0.42f);
		}

		if (Owner.Creature.GetPower<CrownOfLightPower>() is { } existing)
		{
			await PowerCmd.Remove(existing);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_redHpLostSinceLastTurnStart = false;
		SetActiveVisual(MeetsActivationCondition());
		return Task.CompletedTask;
	}

	private void ReloadRelicIcon()
	{
		try
		{
			IReadOnlyList<NRelicInventoryHolder>? relicNodes = NRun.Instance?.GlobalUi?.RelicInventory?.RelicNodes;
			if (relicNodes == null || ReloadRelicMethod == null)
			{
				return;
			}

			NRelicInventoryHolder? holder = relicNodes.FirstOrDefault(node => node?.Relic?.Model == this);
			if (holder?.Relic != null)
			{
				ReloadRelicMethod.Invoke(holder.Relic, Array.Empty<object>());
			}
		}
		catch
		{
			// Ignore UI refresh failures when UI nodes are torn down or headless.
		}
	}
}
