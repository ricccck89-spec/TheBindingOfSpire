using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Consumables;

namespace BindingOfTheSpire.Relics;

public class EchoChamber : RelicModel
{
	private const int MaxHistoryCount = 3;
	private const int AutoEchoRound = 3;

	private static bool _isEchoing;

	private readonly List<string> _history = [];
	private bool _round3EchoTriggered;

	public override RelicRarity Rarity => RelicRarity.Rare;

	public override bool ShowCounter => _history.Count > 0;

	public override int DisplayAmount => _history.Count;

	[SavedProperty]
	public string EchoHistorySerialized
	{
		get => string.Join(",", _history);
		set
		{
			AssertMutable();
			_history.Clear();
			if (!string.IsNullOrWhiteSpace(value))
			{
				foreach (string part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
				{
					if (_history.Count < MaxHistoryCount && ConsumableRegistry.GetDefinition(part) != null)
					{
						_history.Add(part);
					}
				}
			}

			InvokeDisplayAmountChanged();
		}
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new IntVar("MaxHistory", MaxHistoryCount),
		new IntVar("AutoRound", AutoEchoRound)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips
	{
		get
		{
			if (_history.Count == 0)
			{
				return [];
			}

			return
			[
				new HoverTip(
					new LocString("relics", "ECHO_CHAMBER.historyTipTitle"),
					BuildHistoryTooltipBody(),
					Icon)
			];
		}
	}

	public override async Task AfterObtained()
	{
		if (Owner == null)
		{
			return;
		}

		Flash();
		if (!Owner.HasOpenPotionSlots)
		{
			await PlayerCmd.GainMaxPotionCount(1, Owner);
		}

		await GrantInitialConsumableAsync(Owner);
	}

	public override Task BeforeCombatStart()
	{
		_round3EchoTriggered = false;
		return Task.CompletedTask;
	}

	public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
	{
		if (player != Owner
			|| _round3EchoTriggered
			|| _isEchoing
			|| _history.Count == 0
			|| !CombatManager.Instance.IsInProgress
			|| player.Creature.CombatState?.RoundNumber != AutoEchoRound)
		{
			return;
		}

		_round3EchoTriggered = true;
		await EchoLatestCombatConsumableAsync(choiceContext);
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_round3EchoTriggered = false;
		return Task.CompletedTask;
	}

	/// <summary>
	/// Entry point invoked by <see cref="ConsumableManager.OnConsumableUsedSuccessfully"/>
	/// whenever an <see cref="IsaacConsumable"/> finishes executing.
	/// </summary>
	public static void NotifyConsumableUsed(IsaacConsumable consumable, PlayerChoiceContext? choiceContext = null)
	{
		if (consumable?.Owner == null
			|| _isEchoing
			|| ConsumableHelpers.IsInsideMimic
			|| ConsumableHelpers.IsInsideActiveReplay
			|| consumable.ExcludeFromRandomMimic)
		{
			return;
		}

		EchoChamber? echoChamber = consumable.Owner.Relics.OfType<EchoChamber>().FirstOrDefault();
		if (echoChamber == null)
		{
			return;
		}

		TaskHelper.RunSafely(echoChamber.HandleConsumableUsedAsync(consumable, choiceContext));
	}

	private async Task HandleConsumableUsedAsync(IsaacConsumable consumable, PlayerChoiceContext? choiceContext)
	{
		if (Owner == null || _isEchoing || ConsumableHelpers.IsInsideMimic || ConsumableHelpers.IsInsideActiveReplay)
		{
			return;
		}

		string entryId = consumable.Id.Entry;
		if (ConsumableRegistry.GetDefinition(entryId) == null)
		{
			return;
		}

		List<string> snapshot = [.. _history];
		RecordHistoryEntry(entryId);

		if (snapshot.Count == 0)
		{
			return;
		}

		PlayerChoiceContext ctx = choiceContext ?? new ThrowingPlayerChoiceContext();
		_isEchoing = true;
		try
		{
			foreach (string priorId in snapshot)
			{
				if (Owner.Creature.IsDead
					|| RunManager.Instance.IsChangingRooms
					|| ConsumableHelpers.HasActiveSubEvent)
				{
					break;
				}

				ConsumableDefinition? def = ConsumableRegistry.GetDefinition(priorId);
				if (def == null)
				{
					continue;
				}

				Creature? defaultTarget = ResolveDefaultTarget();
				bool executed = await ConsumableHelpers.TryExecuteMimicConsumableAsync(
					ctx,
					Owner,
					defaultTarget,
					def,
					playVoiceover: false);
				if (executed)
				{
					Flash();
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] EchoChamber replay failed: {ex.Message}");
		}
		finally
		{
			_isEchoing = false;
		}
	}

	private async Task EchoLatestCombatConsumableAsync(PlayerChoiceContext choiceContext)
	{
		if (Owner == null || _isEchoing || ConsumableHelpers.IsInsideMimic || ConsumableHelpers.IsInsideActiveReplay)
		{
			return;
		}

		_isEchoing = true;
		try
		{
			for (int i = _history.Count - 1; i >= 0; i--)
			{
				ConsumableDefinition? def = ConsumableRegistry.GetDefinition(_history[i]);
				if (def == null || def.UsageScope == ConsumableUsageScope.OutOfCombatOnly)
				{
					continue;
				}

				Creature? defaultTarget = ResolveDefaultTarget();
				bool executed = await ConsumableHelpers.TryExecuteMimicConsumableAsync(
					choiceContext,
					Owner,
					defaultTarget,
					def,
					playVoiceover: false);
				if (executed)
				{
					Flash();
					break;
				}
			}
		}
		catch (Exception ex)
		{
			Log.Warn($"[IsaacPlugin] EchoChamber Round 3 auto-echo failed: {ex.Message}");
		}
		finally
		{
			_isEchoing = false;
		}
	}

	private void RecordHistoryEntry(string entryId)
	{
		_history.Add(entryId);
		while (_history.Count > MaxHistoryCount)
		{
			_history.RemoveAt(0);
		}

		InvokeDisplayAmountChanged();
	}

	private Creature? ResolveDefaultTarget()
	{
		if (!CombatManager.Instance.IsInProgress || Owner?.Creature?.CombatState == null)
		{
			return null;
		}

		List<Creature> alive = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		return alive.Count > 0 ? Owner.RunState.Rng.CombatTargets.NextItem(alive) : null;
	}

	private static async Task GrantInitialConsumableAsync(Player player)
	{
		if (!player.HasOpenPotionSlots)
		{
			return;
		}

		Rng rng = ConsumableHelpers.GetDeterministicRng(player);
		ConsumableDefinition? def = ConsumableRegistry.RollWeighted(
			rng,
			filter: d => d.IdEntry != "ISAAC_TAROT_JUDGEMENT_REVERSED"
				&& d.Category != ConsumableCategory.Pill);
		def ??= ConsumableRegistry.RollWeighted(rng, filter: d => d.IdEntry != "ISAAC_TAROT_JUDGEMENT_REVERSED");
		if (def == null)
		{
			return;
		}

		PotionModel canonical = ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType));
		if (canonical.ToMutable() is IsaacConsumable consumable)
		{
			await ConsumableManager.TryGrantConsumableAsync(player, consumable);
		}
	}

	private string BuildHistoryTooltipBody()
	{
		StringBuilder sb = new();
		for (int i = 0; i < _history.Count; i++)
		{
			if (i > 0)
			{
				sb.Append('\n');
			}

			string displayName = ResolveConsumableTitle(_history[i]);
			sb.Append(i + 1).Append(". ").Append(displayName);
		}

		return sb.ToString();
	}

	private static string ResolveConsumableTitle(string entryId)
	{
		try
		{
			ConsumableDefinition? def = ConsumableRegistry.GetDefinition(entryId);
			if (def != null)
			{
				PotionModel canonical = ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType));
				return canonical.Title.GetFormattedText();
			}
		}
		catch
		{
		}

		return entryId;
	}
}
