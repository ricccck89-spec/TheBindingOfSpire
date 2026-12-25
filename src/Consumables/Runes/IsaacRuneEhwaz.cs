using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Ehwaz: Outside combat, open a trapdoor to immediately advance to the next Act (or Boss node in the final Act).
/// </summary>
public sealed class IsaacRuneEhwaz : IsaacRuneConsumable
{
	public override string IconFileName => "rune_ehwaz";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;

	protected override bool CanUseAdditionalCheck()
	{
		if (RunManager.Instance == null || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		RunState? runState = (Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState == null)
		{
			return false;
		}
		if (runState.CurrentActIndex + 1 < runState.Acts.Count)
		{
			return true;
		}
		return runState.Map?.BossMapPoint != null && runState.CurrentMapCoord != runState.Map.BossMapPoint.coord;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		RunState? runState = (Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState == null)
		{
			return false;
		}
		if (runState.CurrentActIndex + 1 < runState.Acts.Count)
		{
			ConsumableHelpers.ScheduleDeferredEnterAct(runState.CurrentActIndex + 1);
			return true;
		}
		if (runState.Map?.BossMapPoint != null && runState.CurrentMapCoord != runState.Map.BossMapPoint.coord)
		{
			await ConsumableHelpers.TeleportToMapCoordAsync(runState, runState.Map.BossMapPoint.coord);
			return true;
		}
		return false;
	}
}
