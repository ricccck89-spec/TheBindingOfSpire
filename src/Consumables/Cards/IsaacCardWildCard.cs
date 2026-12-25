using System.Threading.Tasks;
using BindingOfTheSpire.Consumables.Pills;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Wild Card: Copy and trigger the last used Consumable (including Pills) or Active Relic effect.
/// If nothing has been used or it has no valid target/state, consumes with no reaction.
/// </summary>
public sealed class IsaacCardWildCard : IsaacStandardCardConsumable
{
	public override string IconFileName => "wild_card";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override bool ExcludeFromRandomMimic => true;

	protected override bool CanUseAdditionalCheck()
	{
		return !ConsumableHelpers.IsInsideMimic && !ConsumableHelpers.IsInsideActiveReplay;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		ConsumablePlayerSaveData? data = ConsumableManager.GetPlayerSaveData(Owner.NetId, createIfMissing: false);
		if (data == null || data.LastUsedActionKind == 0)
		{
			return true;
		}

		if (data.LastUsedActionKind == 2 && !string.IsNullOrEmpty(data.LastUsedActiveRelicId))
		{
			await ConsumableHelpers.TryReplayActiveRelicAsync(choiceContext, Owner, target, data.LastUsedActiveRelicId);
			return true;
		}

		if (data.LastUsedActionKind == 1)
		{
			if (data.LastUsedConsumableId == "__PILL__" && data.LastUsedPillEffectId >= 0)
			{
				PillEffectDefinition? pillDef = PillEffectRegistry.GetById((PillEffectId)data.LastUsedPillEffectId);
				if (pillDef != null && pillDef.Status == PillImplementationStatus.Implemented)
				{
					PillExecutionContext ctx = new PillExecutionContext(
						choiceContext,
						Owner,
						Owner.Creature,
						data.LastUsedPillWasHorse,
						CombatManager.Instance.IsInProgress);
					if (PillSystemManager.IsEffectAllowedInCurrentState(pillDef, ctx))
					{
						await pillDef.ExecuteAsync(ctx);
						PillPresentationHelper.PlayPillUseFeedback(pillDef, data.LastUsedPillWasHorse, Owner.Creature);
					}
				}
				return true;
			}

			if (!string.IsNullOrEmpty(data.LastUsedConsumableId))
			{
				ConsumableDefinition? def = ConsumableRegistry.GetDefinition(data.LastUsedConsumableId);
				if (def != null)
				{
					await ConsumableHelpers.TryExecuteMimicConsumableAsync(choiceContext, Owner, target, def, playVoiceover: true);
				}
			}
		}

		return true;
	}
}
