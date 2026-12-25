using System.Collections.Generic;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Jera: Clone 1 other held Isaac consumable into an open slot (never clones Jera or itself).
/// </summary>
public sealed class IsaacRuneJera : IsaacRuneConsumable
{
	private IsaacConsumable? _pendingClone;

	public override string IconFileName => "rune_jera";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override bool ExcludeFromRandomMimic => true;

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetClonableConsumablesInSlots(Owner, this).Count > 0;
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		_pendingClone = null;
		List<IsaacConsumable> candidates = ConsumableHelpers.GetClonableConsumablesInSlots(Owner, this);
		if (candidates.Count == 0)
		{
			return Task.FromResult(false);
		}
		IsaacConsumable chosen = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(candidates);
		if (chosen.CanonicalInstance.ToMutable() is not IsaacConsumable clone)
		{
			return Task.FromResult(false);
		}
		clone.RuntimeState = chosen.RuntimeState.Clone();
		if (clone.RuntimeState.RemainingUses <= 0)
		{
			clone.RuntimeState.RemainingUses = clone.DefaultUses;
		}
		_pendingClone = clone;
		return Task.FromResult(true);
	}

	internal override async Task OnAfterConsumedAsync(Player owner)
	{
		if (_pendingClone == null || owner == null)
		{
			return;
		}
		IsaacConsumable clone = _pendingClone;
		_pendingClone = null;
		await ConsumableManager.TryGrantConsumableAsync(owner, clone);
	}
}
