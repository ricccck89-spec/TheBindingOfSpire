using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// I - The Magician: Attacks deal +3 damage and home in on the lowest-HP enemy for this combat.
/// </summary>
public sealed class IsaacTarotMagician : IsaacTarotConsumable
{
	public override int ArcanaNumber => 1;
	public override string TarotId => "the_magician";
	public override string IconFileName => "the_magician";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<TarotMagicianPower>(3m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<TarotMagicianPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.MediumPurple);
		await ConsumableHelpers.ApplyPowerAsync<TarotMagicianPower>(choiceContext, Owner.Creature, base.DynamicVars["TarotMagicianPower"].BaseValue, Owner.Creature);
		return true;
	}
}
