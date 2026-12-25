using System.Threading.Tasks;
using BindingOfTheSpire.Events;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables.Special;

/// <summary>
/// Cracked Key: Outside combat (once per Act), open a secret Red Room exploration event.
/// </summary>
public sealed class IsaacSpecialCrackedKey : IsaacSpecialConsumable
{
	public override string IconFileName => "cracked_key";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_TELEPORT;

	protected override bool CanUseAdditionalCheck()
	{
		if (!ConsumableHelpers.CanEnterSubEvent(Owner))
		{
			return false;
		}
		if (Owner.RunState!.CurrentRoom is EventRoom ev && ev.CanonicalEvent is IsaacRedRoom)
		{
			return false;
		}
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		return runData.CrackedKeyUsedActIndex != Owner.RunState.CurrentActIndex;
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (Owner.RunState == null)
		{
			return Task.FromResult(false);
		}
		ConsumableRunSaveData runData = ConsumableManager.EnsureRunSaveData();
		runData.CrackedKeyUsedActIndex = Owner.RunState.CurrentActIndex;
		ConsumableHelpers.ScheduleDeferredEnterEvent(ModelDb.Event<IsaacRedRoom>());
		return Task.FromResult(true);
	}
}
