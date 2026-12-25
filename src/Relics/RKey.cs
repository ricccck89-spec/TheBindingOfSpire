using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Patches;
using BindingOfTheSpire.Utils;

namespace BindingOfTheSpire.Relics;

public class RKey : RelicModel, IClickableRelic
{
	public const int CardsToUpgradeOnLoop = 3;
	public const int LoopEnemyHpBonusPercent = 35;
	public const int BossLoopStrengthBonus = 2;

	private static readonly ConditionalWeakTable<ICombatState, object> ScaledCombats = new();
	private static readonly ConditionalWeakTable<CombatRoom, object> AwardedBossRooms = new();
	private static readonly object Marker = new();

	private bool _wasUsed;
	private int _loopBossesDefeated;

	/// <summary>
	/// Runtime flag mirroring whether the current run has entered an R Key NG+ Loop.
	/// Prefer <see cref="IsRunInLoop(IRunState?)"/> which also checks persisted relic state across save/load.
	/// </summary>
	public static bool IsLoopActive { get; set; }

	public static bool IsRunInLoop(IRunState? runState)
	{
		if (runState == null)
		{
			return IsLoopActive;
		}
		return runState.Players.Any(p => p.Relics.Any(r => r is RKey { WasUsed: true }));
	}

	public override RelicRarity Rarity => RelicRarity.Ancient;

	public GameActionType GameActionType => GameActionType.NonCombat;

	public TargetType TargetType => TargetType.Self;

	public override bool IsUsedUp => _wasUsed;

	public override bool ShowCounter => _wasUsed && _loopBossesDefeated > 0;

	public override int DisplayAmount => _loopBossesDefeated * BossLoopStrengthBonus;

	public bool Activated => !_wasUsed && !CombatManager.Instance.IsInProgress;

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("Upgrades", CardsToUpgradeOnLoop),
		new IntVar("HpPercent", LoopEnemyHpBonusPercent),
		new PowerVar<StrengthPower>(BossLoopStrengthBonus),
		new IntVar("LoopStrength", 0m)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>()
	];

	[SavedProperty]
	public bool WasUsed
	{
		get => _wasUsed;
		set
		{
			AssertMutable();
			_wasUsed = value;
			if (_wasUsed)
			{
				IsLoopActive = true;
				Status = RelicStatus.Disabled;
			}
			InvokeDisplayAmountChanged();
		}
	}

	[SavedProperty]
	public int LoopBossesDefeated
	{
		get => _loopBossesDefeated;
		set
		{
			AssertMutable();
			_loopBossesDefeated = Math.Max(0, value);
			if (DynamicVars.ContainsKey("LoopStrength"))
			{
				DynamicVars["LoopStrength"].BaseValue = _loopBossesDefeated * BossLoopStrengthBonus;
			}
			InvokeDisplayAmountChanged();
		}
	}

	public override async Task BeforeCombatStart()
	{
		if (!_wasUsed || Owner?.Creature?.CombatState == null)
		{
			return;
		}

		ICombatState combatState = Owner.Creature.CombatState;
		if (ScaledCombats.TryGetValue(combatState, out _))
		{
			return;
		}
		ScaledCombats.AddOrUpdate(combatState, Marker);

		// NG+ Loop Ascension: all enemies gain +35% Max HP
		foreach (Creature enemy in combatState.Enemies)
		{
			if (enemy.IsAlive && enemy.MaxHp > 0)
			{
				int boostedHp = Math.Max(enemy.MaxHp + 1, (int)Math.Round(enemy.MaxHp * (1m + LoopEnemyHpBonusPercent / 100m)));
				enemy.SetMaxHpInternal(boostedHp);
				enemy.SetCurrentHpInternal(boostedHp);
			}
		}

		// Permanent team Strength bonus accumulated from NG+ Loop Boss victories
		int teamStrength = _loopBossesDefeated * BossLoopStrengthBonus;
		if (teamStrength > 0)
		{
			Flash();
			PlayerChoiceContext ctx = new BlockingPlayerChoiceContext();
			foreach (Player player in combatState.Players)
			{
				if (player.Creature.IsAlive)
				{
					await PowerCmd.Apply<StrengthPower>(ctx, player.Creature, teamStrength, player.Creature, null);
				}
			}
		}
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		await base.AfterCombatVictory(room);
		if (!_wasUsed || room.RoomType != RoomType.Boss)
		{
			return;
		}

		if (AwardedBossRooms.TryGetValue(room, out _))
		{
			return;
		}
		AwardedBossRooms.AddOrUpdate(room, Marker);

		Flash();
		LoopBossesDefeated = _loopBossesDefeated + 1;
	}

	public Task OnLeftClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton) =>
		Task.CompletedTask;

	public async Task OnRightClick(PlayerChoiceContext playerChoiceContext, InputEventMouseButton eventMouseButton)
	{
		if (!eventMouseButton.Pressed || _wasUsed || CombatManager.Instance.IsInProgress)
		{
			return;
		}

		WasUsed = true;
		IsLoopActive = true;
		RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_R_KEY, 0.78f);
		Status = RelicStatus.Disabled;

		// Full team heal + deterministically upgrade 3 random upgradable cards per player
		foreach (Player player in Owner.RunState.Players)
		{
			if (player.Creature.IsAlive)
			{
				int missingHp = player.Creature.MaxHp - player.Creature.CurrentHp;
				if (missingHp > 0)
				{
					await CreatureCmd.Heal(player.Creature, missingHp);
				}
			}

			List<CardModel> upgradable = player.Deck.Cards.Where(c => c.IsUpgradable).ToList();
			int toUpgrade = Math.Min(CardsToUpgradeOnLoop, upgradable.Count);
			for (int i = 0; i < toUpgrade; i++)
			{
				int idx = player.PlayerRng.Rewards.NextInt(0, upgradable.Count);
				CardModel picked = upgradable[idx];
				upgradable.RemoveAt(idx);
				CardCmd.Upgrade(picked);
			}
		}

		NMapScreen.Instance?.SetTravelEnabled(enabled: true);

		bool hasMadeDevilDeal = IsaacPlugin.modSave.DealWithDevil.Values.Any(dealt => dealt);
		if (!hasMadeDevilDeal)
		{
			IsaacPlugin.modSave.DevilRoomOpenRate = 50f;
			IsaacPlugin.modSave.AngelRoomOpenRate = 50f;
		}
		else
		{
			IsaacPlugin.modSave.DevilRoomOpenRate = 100f;
			IsaacPlugin.modSave.AngelRoomOpenRate = 0f;
		}

		IsaacPlugin.modSave.DevilRateReduced = false;
		IsaacPlugin.BroadcastRunStateIfHost();
		await RunManager.Instance.EnterAct(0);
		NTopBarDevilAngelPatch.Refresh(force: true);
	}
}
