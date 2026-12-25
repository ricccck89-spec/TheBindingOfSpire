using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// ? Card: Copy and trigger the effect of the last active Relic you used (without consuming charges).
/// </summary>
public sealed class IsaacCardQuestionMark : IsaacStandardCardConsumable
{
	public override string IconFileName => "question_mark_card";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;

	protected override bool CanUseAdditionalCheck()
	{
		if (ConsumableHelpers.IsInsideMimic || ConsumableHelpers.IsInsideActiveReplay)
		{
			return false;
		}
		ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(Owner.NetId, createIfMissing: false);
		return ConsumableHelpers.CanReplayActiveRelicInCurrentState(Owner, data?.LastUsedActiveRelicId);
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(Owner.NetId, createIfMissing: false);
		if (data == null || string.IsNullOrEmpty(data.LastUsedActiveRelicId))
		{
			return false;
		}
		return await ConsumableHelpers.TryReplayActiveRelicAsync(choiceContext, Owner, target, data.LastUsedActiveRelicId);
	}
}
