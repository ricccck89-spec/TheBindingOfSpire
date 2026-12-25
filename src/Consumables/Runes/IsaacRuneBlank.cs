using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Blank Rune: Randomly triggers 1 legal normal Rune effect (never triggers Blank Rune, Black Rune, or Rune Shard).
/// </summary>
public sealed class IsaacRuneBlank : IsaacRuneConsumable
{
	private static readonly string[] EligibleRuneIds = new[]
	{
		"ISAAC_RUNE_HAGALAZ",
		"ISAAC_RUNE_DAGAZ",
		"ISAAC_RUNE_ANSUZ",
		"ISAAC_RUNE_PERTHRO",
		"ISAAC_RUNE_BERKANO",
		"ISAAC_RUNE_ALGIZ"
	};

	public override string IconFileName => "rune_blank";
	public override string? VoiceoverFileName => null;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override bool ExcludeFromRandomMimic => true;

	private List<ConsumableDefinition> GetEligibleCandidates()
	{
		List<ConsumableDefinition> result = new List<ConsumableDefinition>();
		foreach (string idEntry in EligibleRuneIds)
		{
			ConsumableDefinition? def = ConsumableRegistry.GetDefinition(idEntry);
			if (def == null)
			{
				continue;
			}
			PotionModel canonical = ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType));
			if (canonical.ToMutable() is IsaacConsumable probe && !probe.ExcludeFromRandomMimic)
			{
				probe.Owner = Owner;
				if (probe.CanMimicExecuteInCurrentState())
				{
					result.Add(def);
				}
			}
		}
		return result;
	}

	protected override bool CanUseAdditionalCheck()
	{
		return !ConsumableHelpers.IsInsideMimic && GetEligibleCandidates().Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<ConsumableDefinition> candidates = GetEligibleCandidates();
		if (candidates.Count == 0)
		{
			return false;
		}
		ConsumableDefinition chosen = ConsumableHelpers.GetDeterministicRng(Owner).NextItem(candidates);
		return await ConsumableHelpers.TryExecuteMimicConsumableAsync(choiceContext, Owner, target, chosen, playVoiceover: true);
	}
}
