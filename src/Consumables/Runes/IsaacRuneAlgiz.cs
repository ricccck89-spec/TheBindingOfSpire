using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Algiz: Gain 2 turns of Intangible.
/// </summary>
public sealed class IsaacRuneAlgiz : IsaacRuneConsumable
{
	public override string IconFileName => "rune_algiz";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_BOOK_OF_SHADOWS;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<IntangiblePower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<IntangiblePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Cyan);
		await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(choiceContext, Owner.Creature, base.DynamicVars["IntangiblePower"].BaseValue, Owner.Creature);
		return true;
	}
}
