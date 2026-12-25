using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// 0 - The Fool: In non-Boss combat, escape without rewards; outside combat, return to the Act's starting node.
/// </summary>
public sealed class IsaacTarotFool : IsaacTarotConsumable
{
	public override int ArcanaNumber => 0;
	public override string TarotId => "the_fool";
	public override string IconFileName => "the_fool";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override bool CanUseAdditionalCheck()
	{
		if (CombatManager.Instance.IsInProgress)
		{
			return !ConsumableHelpers.IsBossCombat(Owner);
		}
		if (RunManager.Instance == null || RunManager.Instance.IsChangingRooms)
		{
			return false;
		}
		RunState? runState = (Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		return runState?.Map?.StartingMapPoint != null && runState.CurrentMapCoord != runState.Map.StartingMapPoint.coord;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (CombatManager.Instance.IsInProgress)
		{
			await RelicPresentationHelper.PlayTeleportOutAsync(Owner.Creature, playSfx: true, restoreVisualsAtEnd: false);
			return await ConsumableHelpers.EscapeCurrentCombatAsync(Owner);
		}
		RunState? runState = (Owner.RunState as RunState) ?? RunManager.Instance.DebugOnlyGetState();
		if (runState?.Map?.StartingMapPoint == null)
		{
			return false;
		}
		RelicPresentationHelper.MarkPendingTeleportIn();
		await RelicPresentationHelper.PlayTeleportOutAsync(Owner.Creature, playSfx: true, restoreVisualsAtEnd: false);
		AbstractRoom? preFinished = runState.Map.StartingMapPoint.PointType == MapPointType.Ancient
			? new MapRoom()
			: null;
		await ConsumableHelpers.TeleportToMapCoordAsync(runState, runState.Map.StartingMapPoint.coord, preFinished);
		return true;
	}
}
