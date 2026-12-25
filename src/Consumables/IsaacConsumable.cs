using System;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables;

/// <summary>
/// Unified base class for all Isaac consumables (Cards, Pills, future Runes &amp; Special items).
/// Reuses vanilla <see cref="PotionModel"/> slots, procurement, UI, targeting, and action queue.
/// </summary>
public abstract class IsaacConsumable : PotionModel
{
	private ConsumableInstanceState _runtimeState = new ConsumableInstanceState();

	public abstract ConsumableCategory Category { get; }

	public abstract ConsumableUsageScope UsageScope { get; }

	public virtual bool ConsumeOnUse => true;

	public virtual int DefaultUses => 1;

	public virtual bool IsReversed => false;

	public virtual int DropWeight => 10;

	public virtual bool ExcludeFromRandomMimic => false;

	public virtual string? VoiceoverPckPath => null;

	public virtual string? EmbeddedUseSfx => null;

	public abstract string CustomIconPath { get; }

	public virtual string? CustomOutlinePath => null;

	public sealed override PotionUsage Usage => UsageScope switch
	{
		ConsumableUsageScope.CombatOnly => PotionUsage.CombatOnly,
		ConsumableUsageScope.OutOfCombatOnly => PotionUsage.AnyTime,
		ConsumableUsageScope.AnyTime => PotionUsage.AnyTime,
		_ => PotionUsage.AnyTime
	};

	public ConsumableInstanceState RuntimeState
	{
		get => _runtimeState;
		internal set => _runtimeState = value ?? new ConsumableInstanceState { RemainingUses = DefaultUses };
	}

	internal bool LastExecutionSucceeded { get; set; }

	internal int LastSlotIndex { get; set; } = -1;

	internal bool UseSoundPlayedThisUse { get; set; }

	internal GameAction? CurrentUseAction { get; set; }

	public sealed override bool PassesCustomUsabilityCheck
	{
		get
		{
			if (!base.IsMutable || Owner == null || Owner.Creature.IsDead)
			{
				return false;
			}
			if (RunManager.Instance.IsChangingRooms)
			{
				return false;
			}
			bool inCombat = CombatManager.Instance.IsInProgress;
			if (UsageScope == ConsumableUsageScope.CombatOnly && !inCombat)
			{
				return false;
			}
			if (UsageScope == ConsumableUsageScope.OutOfCombatOnly && inCombat)
			{
				return false;
			}
			return CanUseAdditionalCheck();
		}
	}

	protected virtual bool CanUseAdditionalCheck()
	{
		return true;
	}

	public virtual LocString? GetCustomTitle()
	{
		return null;
	}

	public virtual LocString? GetCustomDescription()
	{
		return null;
	}

	protected override void AfterCloned()
	{
		base.AfterCloned();
		_runtimeState = new ConsumableInstanceState
		{
			RemainingUses = DefaultUses,
			IsIdentified = true
		};
		LastExecutionSucceeded = false;
		LastSlotIndex = -1;
		UseSoundPlayedThisUse = false;
		CurrentUseAction = null;
	}

	protected virtual bool CanExecute(PlayerChoiceContext choiceContext, Creature? target)
	{
		return true;
	}

	internal bool CanMimicExecuteInCurrentState()
	{
		if (Owner == null || Owner.Creature.IsDead || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		bool inCombat = CombatManager.Instance.IsInProgress;
		if (UsageScope == ConsumableUsageScope.CombatOnly && !inCombat)
		{
			return false;
		}
		if (UsageScope == ConsumableUsageScope.OutOfCombatOnly && inCombat)
		{
			return false;
		}
		return CanUseAdditionalCheck();
	}

	internal Task<bool> ExecuteMimicAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		return OnExecuteAsync(choiceContext, target);
	}

	internal virtual Task OnAfterConsumedAsync(MegaCrit.Sts2.Core.Entities.Players.Player owner)
	{
		return Task.CompletedTask;
	}

	protected abstract Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target);

	protected sealed override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
	{
		LastExecutionSucceeded = false;
		UseSoundPlayedThisUse = false;
		if (!PassesCustomUsabilityCheck || !CanExecute(choiceContext, target))
		{
			Log.Info($"[IsaacPlugin] Consumable {base.Id.Entry} pre-execution check failed; item will be preserved.");
			return;
		}
		bool ok = false;
		try
		{
			ok = await OnExecuteAsync(choiceContext, target);
		}
		catch (Exception ex)
		{
			Log.Error($"[IsaacPlugin] Consumable {base.Id.Entry} execution failed with exception: {ex}");
			ok = false;
		}
		LastExecutionSucceeded = ok;
		if (ok)
		{
			if (ConsumeOnUse && RuntimeState.RemainingUses > 0)
			{
				RuntimeState.RemainingUses--;
			}
			ConsumableManager.OnConsumableUsedSuccessfully(this, choiceContext);
		}
	}

	internal bool ShouldRestoreAfterUse()
	{
		if (!LastExecutionSucceeded)
		{
			return true;
		}
		if (!ConsumeOnUse)
		{
			return true;
		}
		return RuntimeState.RemainingUses > 0;
	}
}
