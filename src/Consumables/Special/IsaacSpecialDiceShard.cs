using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Special;

/// <summary>
/// Dice Shard: Transform ALL non-Curse/non-Status cards in your hand into random cards of the same rarity and gain 1 Energy.
/// </summary>
public sealed class IsaacSpecialDiceShard : IsaacSpecialConsumable
{
	public override string IconFileName => "dice_shard";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override string? EmbeddedUseSfx => AudioClipIds.RELIC_D6_ROLL;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(1)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return PileType.Hand.GetPile(Owner).Cards.Any((CardModel c) =>
			c.IsTransformable && (c.Rarity == CardRarity.Basic || c.Rarity == CardRarity.Common || c.Rarity == CardRarity.Uncommon || c.Rarity == CardRarity.Rare));
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Cyan);
		await ConsumableHelpers.TransformAllHandCardsSameRarityAsync(choiceContext, Owner);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		return true;
	}
}
