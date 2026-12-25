using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BindingOfTheSpire.Relics;
using MegaCrit.Sts2.Core.Models;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace BindingOfTheSpire.Consumables.Pills;

/// <summary>
/// Central coordinator for per-run pill color mapping, identification, deterministic synced RNG,
/// Gold Pill, Vurp! history, Puberty counter, ??? combat-start effects, and Telepills map travel.
/// </summary>
public static class PillSystemManager
{
	public static readonly PillColorId[] StandardColors = new PillColorId[]
	{
		PillColorId.BlueBlue,
		PillColorId.WhiteBlue,
		PillColorId.OrangeOrange,
		PillColorId.WhiteWhite,
		PillColorId.RedDotsRed,
		PillColorId.PinkRed,
		PillColorId.BlueCadetBlue,
		PillColorId.YellowOrange,
		PillColorId.OrangeDotsWhite,
		PillColorId.WhiteAzure,
		PillColorId.BlackYellow,
		PillColorId.WhiteBlack,
		PillColorId.WhiteYellow
	};

	public static string GetColorKey(PillColorId color)
	{
		return color.ToString();
	}

	public static ulong DeriveDeterministicSeed(string? seedText)
	{
		string text = string.IsNullOrEmpty(seedText) ? "Sts2IsaacDefaultPillSeed" : seedText;
		byte[] bytes = Encoding.UTF8.GetBytes(text);
		ulong hash = 14695981039346656037UL;
		for (int i = 0; i < bytes.Length; i++)
		{
			hash ^= bytes[i];
			hash *= 1099511628211UL;
		}
		hash ^= 0x9E3779B97F4A7C15UL;
		return SplitMix64(hash);
	}

	private static ulong SplitMix64(ulong x)
	{
		x += 0x9E3779B97F4A7C15UL;
		x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
		x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
		return x ^ (x >> 31);
	}

	public static int NextDeterministicInt(int maxExclusive)
	{
		if (maxExclusive <= 1)
		{
			return 0;
		}
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		if (runData.PillRngSeed == 0UL)
		{
			runData.PillRngSeed = DeriveDeterministicSeed(RunManager.Instance?.DebugOnlyGetState()?.Rng?.StringSeed);
		}
		uint step = (uint)runData.PillRngCounter;
		runData.PillRngCounter++;
		ulong mixed = SplitMix64(runData.PillRngSeed ^ ((ulong)step * 0x9E3779B97F4A7C15UL));
		return (int)(mixed % (ulong)(uint)maxExclusive);
	}

	public static float NextDeterministicFloat()
	{
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		if (runData.PillRngSeed == 0UL)
		{
			runData.PillRngSeed = DeriveDeterministicSeed(RunManager.Instance?.DebugOnlyGetState()?.Rng?.StringSeed);
		}
		uint step = (uint)runData.PillRngCounter;
		runData.PillRngCounter++;
		ulong mixed = SplitMix64(runData.PillRngSeed ^ ((ulong)step * 0x9E3779B97F4A7C15UL));
		return (float)((mixed >> 40) / (double)(1 << 24));
	}

	public static void InitializeForNewRun(IRunState? runState)
	{
		PillEffectRegistry.EnsureRegistered();
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		runData.PillColorToEffect.Clear();
		runData.IdentifiedPillColors.Clear();
		runData.LastGoldPillEffectId = -1;
		runData.LastGoldPillWasHorse = false;
		runData.PillRngSeed = DeriveDeterministicSeed(runState?.Rng?.StringSeed);
		runData.PillRngCounter = 0;

		if (runData.Players != null)
		{
			foreach (ConsumablePlayerSaveData pData in runData.Players.Values)
			{
				pData.LastUsedPillEffectId = -1;
				pData.LastUsedPillWasHorse = false;
				pData.PubertyUseCount = 0;
				pData.PendingQuestionMarkNormal = 0;
				pData.PendingQuestionMarkHorse = 0;
			}
		}

		GenerateColorMapping(runData);
		IsaacPlugin.BroadcastRunStateIfHost();
		Log.Info($"[IsaacPlugin.Pills] Generated per-run 13-color pill mapping (seed={runData.PillRngSeed:X16}).");
	}

	public static void EnsureRunMappingInitialized(IRunState? runState = null)
	{
		PillEffectRegistry.EnsureRegistered();
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		if (IsMappingComplete(runData))
		{
			return;
		}
		if (runData.PillRngSeed == 0UL)
		{
			IRunState? active = runState ?? RunManager.Instance?.DebugOnlyGetState();
			runData.PillRngSeed = DeriveDeterministicSeed(active?.Rng?.StringSeed);
		}
		GenerateColorMapping(runData);
		Log.Info($"[IsaacPlugin.Pills] Backfilled missing 13-color pill mapping (seed={runData.PillRngSeed:X16}).");
	}

	private static bool IsMappingComplete(ConsumableRunSaveData runData)
	{
		if (runData.PillColorToEffect == null || runData.PillColorToEffect.Count < StandardColors.Length)
		{
			return false;
		}
		foreach (PillColorId color in StandardColors)
		{
			if (!runData.PillColorToEffect.TryGetValue(GetColorKey(color), out string? effectKey)
				|| string.IsNullOrEmpty(effectKey)
				|| PillEffectRegistry.GetByKey(effectKey) is not { Status: PillImplementationStatus.Implemented })
			{
				return false;
			}
		}
		return true;
	}

	private static void GenerateColorMapping(ConsumableRunSaveData runData)
	{
		List<PillEffectDefinition> pool = PillEffectRegistry.ActiveEffects.ToList();
		ulong state = runData.PillRngSeed != 0UL ? runData.PillRngSeed : 0x517CC1B727220A95UL;
		for (int i = pool.Count - 1; i > 0; i--)
		{
			state = SplitMix64(state);
			int j = (int)(state % (ulong)(uint)(i + 1));
			(pool[i], pool[j]) = (pool[j], pool[i]);
		}

		runData.PillColorToEffect.Clear();
		for (int i = 0; i < StandardColors.Length && i < pool.Count; i++)
		{
			runData.PillColorToEffect[GetColorKey(StandardColors[i])] = pool[i].Key;
		}
	}

	public static PillEffectDefinition? GetEffectForColor(PillColorId color)
	{
		if (color == PillColorId.Gold)
		{
			return null;
		}
		EnsureRunMappingInitialized();
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		if (runData.PillColorToEffect.TryGetValue(GetColorKey(color), out string? key) && !string.IsNullOrEmpty(key))
		{
			return PillEffectRegistry.GetByKey(key);
		}
		return null;
	}

	public static bool IsColorIdentified(PillColorId color)
	{
		if (color == PillColorId.Gold)
		{
			return true;
		}
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		return runData.IdentifiedPillColors.Contains(GetColorKey(color));
	}

	public static bool MarkColorIdentified(PillColorId color)
	{
		if (color == PillColorId.Gold)
		{
			return false;
		}
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		string key = GetColorKey(color);
		bool newlyIdentified = false;
		if (!runData.IdentifiedPillColors.Contains(key))
		{
			runData.IdentifiedPillColors.Add(key);
			newlyIdentified = true;
			Log.Info($"[IsaacPlugin.Pills] Identified pill color {key} -> {GetEffectForColor(color)?.EnglishName ?? "Unknown"}.");
		}
		SyncIdentifiedStateOnActiveSlots(color);
		RefreshPotionBarUi();
		return newlyIdentified;
	}

	private static void SyncIdentifiedStateOnActiveSlots(PillColorId color)
	{
		RunState? runState = RunManager.Instance?.DebugOnlyGetState();
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			for (int i = 0; i < player.PotionSlots.Count; i++)
			{
				if (player.PotionSlots[i] is IsaacPillConsumable pill && pill.PillColor == color)
				{
					pill.RuntimeState.IsIdentified = true;
					ConsumableManager.SaveSlotState(player, i, pill);
				}
			}
		}
	}

	public static void RefreshPotionBarUi()
	{
		if (TestMode.IsOn || NonInteractiveMode.IsActive)
		{
			return;
		}
		try
		{
			NPotionContainer? container = NRun.Instance?.GlobalUi?.TopBar?.PotionContainer;
			if (container == null || !GodotObject.IsInstanceValid(container))
			{
				return;
			}
			RefreshPotionsRecursive(container);
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin.Pills] RefreshPotionBarUi failed: {ex.Message}");
		}
	}

	private static void RefreshPotionsRecursive(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is NPotion np && GodotObject.IsInstanceValid(np))
			{
				np.Model = np.Model;
			}
			else if (child.GetChildCount() > 0)
			{
				RefreshPotionsRecursive(child);
			}
		}
	}

	public static void RecordLastUsedPill(Player player, PillEffectId effectId, bool isHorse)
	{
		if (player == null || effectId == PillEffectId.Vurp)
		{
			return;
		}
		ConsumablePlayerSaveData data = ConsumableManager.GetOrCreatePlayerSaveData(player.NetId);
		data.LastUsedPillEffectId = (int)effectId;
		data.LastUsedPillWasHorse = isHorse;
		data.LastUsedConsumableId = "__PILL__";
		data.LastUsedActionKind = 1;
	}

	public static async Task<bool> ExecuteStandardPillAsync(IsaacPillConsumable pill, PlayerChoiceContext choiceContext, Creature? target)
	{
		Player player = pill.Owner;
		PillEffectDefinition? def = GetEffectForColor(pill.PillColor);
		if (def == null || def.Status != PillImplementationStatus.Implemented)
		{
			Log.Warn($"[IsaacPlugin.Pills] Missing active effect mapping for pill color {pill.PillColor}.");
			return false;
		}

		bool isInCombat = CombatManager.Instance.IsInProgress;
		PillExecutionContext ctx = new PillExecutionContext(
			choiceContext,
			player,
			target,
			pill.IsHorsePill,
			isInCombat,
			isFromGoldPill: false,
			isFromVurp: false,
			sourcePill: pill);

		bool identifiedBefore = IsColorIdentified(pill.PillColor);
		if (identifiedBefore && !IsEffectAllowedInCurrentState(def, ctx))
		{
			return false;
		}

		bool ok = true;
		if (IsEffectAllowedInCurrentState(def, ctx))
		{
			ok = await def.ExecuteAsync(ctx);
		}
		else
		{
			Log.Info($"[IsaacPlugin.Pills] Unidentified pill {def.Key} used outside its combat/map window; identified without crashing.");
		}

		if (ok)
		{
			MarkColorIdentified(pill.PillColor);
			if (def.Id != PillEffectId.Vurp)
			{
				RecordLastUsedPill(player, def.Id, pill.IsHorsePill);
			}
			// PHD (ID 75) & False PHD (ID 654) synergy on negative pills
			if (def.Polarity == PillPolarity.Negative && player.Relics != null)
			{
				RelicModel? phd = player.Relics.FirstOrDefault((RelicModel r) => r is Phd);
				if (phd != null)
				{
					phd.Flash();
					await MegaCrit.Sts2.Core.Commands.CreatureCmd.Heal(player.Creature, 8m);
				}
				RelicModel? falsePhd = player.Relics.FirstOrDefault((RelicModel r) => r is FalsePhd);
				if (falsePhd != null)
				{
					falsePhd.Flash();
					await BindingOfTheSpire.Commands.SoulShieldCommand.GainSoulHeart(player, 5);
					if (isInCombat)
					{
						await MegaCrit.Sts2.Core.Commands.PowerCmd.Apply<MegaCrit.Sts2.Core.Models.Powers.StrengthPower>(choiceContext, player.Creature, 2m, player.Creature, null);
					}
				}
			}
			PillPresentationHelper.PlayPillUseFeedback(def, pill.IsHorsePill, player.Creature, bannerTextOverride: ctx.EffectiveBannerTextOverride);
			IsaacPlugin.BroadcastRunStateIfHost();
		}
		return ok;
	}

	public static async Task<bool> ExecuteGoldPillAsync(IsaacPillConsumable pill, PlayerChoiceContext choiceContext, Creature? target)
	{
		PillEffectRegistry.EnsureRegistered();
		IReadOnlyList<PillEffectDefinition> allEffects = PillEffectRegistry.ActiveEffects;
		if (allEffects.Count == 0)
		{
			return false;
		}

		Player player = pill.Owner;
		bool isInCombat = CombatManager.Instance.IsInProgress;
		PillExecutionContext ctx = new PillExecutionContext(
			choiceContext,
			player,
			target,
			pill.IsHorsePill,
			isInCombat,
			isFromGoldPill: true,
			isFromVurp: false,
			sourcePill: pill);

		List<PillEffectDefinition> eligible = allEffects
			.Where((PillEffectDefinition d) => IsEffectAllowedInCurrentState(d, ctx))
			.ToList();
		IReadOnlyList<PillEffectDefinition> pool = eligible.Count > 0 ? eligible : allEffects;
		int rolledIndex = NextDeterministicInt(pool.Count);
		PillEffectDefinition picked = pool[rolledIndex];

		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		runData.LastGoldPillEffectId = (int)picked.Id;
		runData.LastGoldPillWasHorse = pill.IsHorsePill;

		Log.Info($"[IsaacPlugin.Pills] Gold Pill (horse={pill.IsHorsePill}) rolled {picked.EnglishName} (id={(int)picked.Id}) for player {player.NetId}.");

		if (IsEffectAllowedInCurrentState(picked, ctx))
		{
			await picked.ExecuteAsync(ctx);
		}
		if (picked.Id != PillEffectId.Vurp)
		{
			RecordLastUsedPill(player, picked.Id, pill.IsHorsePill);
		}
		PillPresentationHelper.PlayPillUseFeedback(picked, pill.IsHorsePill, player.Creature, bannerTextOverride: ctx.EffectiveBannerTextOverride);

		int nextUseCount = pill.RuntimeState.GoldUsesCount + 1;
		pill.RuntimeState.GoldUsesCount = nextUseCount;

		float vanishRoll = NextDeterministicFloat();
		float vanishChance = pill.IsHorsePill ? GoldPillConfig.HorseVanishChancePerUse : GoldPillConfig.VanishChancePerUse;
		bool shouldVanish = nextUseCount >= GoldPillConfig.MaxConsecutiveUses
			|| (nextUseCount >= GoldPillConfig.MinUsesBeforeVanish && vanishRoll < vanishChance);

		// IsaacConsumable.OnUse decrements RemainingUses by 1 AFTER OnExecuteAsync returns true.
		// Setting RemainingUses = 2 leaves 1 -> ShouldRestoreAfterUse() == true (keeps Gold Pill in slot).
		// Setting RemainingUses = 1 leaves 0 -> ShouldRestoreAfterUse() == false (consumes Gold Pill).
		pill.RuntimeState.RemainingUses = shouldVanish ? 1 : 2;
		IsaacPlugin.BroadcastRunStateIfHost();
		return true;
	}

	public static bool IsEffectAllowedInCurrentState(PillEffectDefinition def, PillExecutionContext ctx)
	{
		if (def.IdentifiedUsageScope == ConsumableUsageScope.CombatOnly && !ctx.IsInCombat)
		{
			return false;
		}
		if (def.IdentifiedUsageScope == ConsumableUsageScope.OutOfCombatOnly && ctx.IsInCombat)
		{
			return false;
		}
		return def.CanExecuteIdentified == null || def.CanExecuteIdentified(ctx);
	}

	public static List<MapPoint> GetValidNextMapPoints(Player? player)
	{
		if (player == null || CombatManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return new List<MapPoint>();
		}
		RunState? runState = (player.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return new List<MapPoint>();
		}
		MapPoint? current = runState.CurrentMapPoint ?? runState.Map.StartingMapPoint;
		if (current?.Children != null && current.Children.Count > 0)
		{
			return current.Children.OrderBy((MapPoint p) => p.coord.col).ThenBy((MapPoint p) => p.coord.row).ToList();
		}
		if (runState.Map.StartingMapPoint != null && current == null)
		{
			return new List<MapPoint> { runState.Map.StartingMapPoint };
		}
		return new List<MapPoint>();
	}

	public static async Task<bool> ExecuteTelepillsAsync(PillExecutionContext ctx)
	{
		if (CombatManager.Instance.IsInProgress || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		RunState? runState = (ctx.Player?.RunState as RunState) ?? RunManager.Instance?.DebugOnlyGetState();
		if (runState?.Map == null)
		{
			return false;
		}
		MapCoord? currentCoord = runState.CurrentMapCoord;
		List<MapPoint> allCandidates = runState.Map.GetAllMapPoints()
			.Where((MapPoint p) => p.PointType != MapPointType.Boss
				&& p.PointType != MapPointType.Ancient
				&& (currentCoord == null || p.coord != currentCoord.Value))
			.OrderBy((MapPoint p) => p.coord.row)
			.ThenBy((MapPoint p) => p.coord.col)
			.ToList();
		if (allCandidates.Count == 0)
		{
			return false;
		}
		List<MapPoint> unvisited = allCandidates.Where((MapPoint p) => !runState.VisitedMapCoords.Contains(p.coord)).ToList();
		List<MapPoint> pool = unvisited.Count > 0 ? unvisited : allCandidates;
		int idx = NextDeterministicInt(pool.Count);
		MapPoint chosen = pool[idx];

		await ConsumableHelpers.TeleportToMapCoordAsync(runState, chosen.coord);
		Log.Info($"[IsaacPlugin.Pills] Telepills randomly teleported party within act to ({chosen.coord.col}, {chosen.coord.row}).");
		return true;
	}

	public static async Task OnBeforeCombatStartAsync(IRunState runState, ICombatState? combatState)
	{
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			if (!player.Creature.IsAlive)
			{
				continue;
			}
			ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(player.NetId, createIfMissing: false);
			if (data == null)
			{
				continue;
			}
			int normalCount = data.PendingQuestionMarkNormal;
			int horseCount = data.PendingQuestionMarkHorse;
			if (normalCount <= 0 && horseCount <= 0)
			{
				continue;
			}
			data.PendingQuestionMarkNormal = 0;
			data.PendingQuestionMarkHorse = 0;

			int pairs = normalCount + horseCount * 2;
			PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
			for (int i = 0; i < pairs; i++)
			{
				await ApplyRandomQuestionMarkPairAsync(ctx, player);
			}
		}
	}

	private static async Task ApplyRandomQuestionMarkPairAsync(PlayerChoiceContext ctx, Player player)
	{
		int posRoll = NextDeterministicInt(5);
		switch (posRoll)
		{
		case 0:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(ctx, player.Creature, 2m, player.Creature);
			break;
		case 1:
			await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(ctx, player.Creature, 2m, player.Creature);
			break;
		case 2:
			await ConsumableHelpers.GainBlockAsync(player.Creature, 12m);
			break;
		case 3:
			await ConsumableHelpers.ApplyPowerAsync<EnergyNextTurnPower>(ctx, player.Creature, 1m, player.Creature);
			break;
		default:
			await ConsumableHelpers.ApplyPowerAsync<DrawCardsNextTurnPower>(ctx, player.Creature, 2m, player.Creature);
			break;
		}

		int negRoll = NextDeterministicInt(5);
		switch (negRoll)
		{
		case 0:
			await ConsumableHelpers.ApplyPowerAsync<WeakPower>(ctx, player.Creature, 2m, player.Creature);
			break;
		case 1:
			await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(ctx, player.Creature, 2m, player.Creature);
			break;
		case 2:
			await MegaCrit.Sts2.Core.Commands.PowerCmd.Apply<StrengthPower>(ctx, player.Creature, -1m, player.Creature, null);
			break;
		case 3:
			await ConsumableHelpers.ApplyPowerAsync<PillTearsDownPower>(ctx, player.Creature, 1m, player.Creature);
			break;
		default:
			await ConsumableHelpers.LoseHpNonLethalAsync(ctx, player.Creature, 4);
			break;
		}
	}
}
