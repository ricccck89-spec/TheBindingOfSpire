using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Perthro: Outside combat, reroll unclaimed relics in the current Rewards screen, Shop, Treasure Room, or Devil/Angel Room.
/// </summary>
public sealed class IsaacRunePerthro : IsaacRuneConsumable
{
	public override string IconFileName => "rune_perthro";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.OutOfCombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_D6_ROLL;

	protected override bool CanUseAdditionalCheck()
	{
		return RelicRerollHelper.CanRerollCurrentContext(Owner);
	}

	protected override Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		return Task.FromResult(RelicRerollHelper.ExecuteCurrentContext(Owner, "Perthro"));
	}
}
