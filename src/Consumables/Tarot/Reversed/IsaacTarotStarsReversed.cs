using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XVII - The Stars?: Add 1 random Rare Attack and 1 random Rare Skill with Ethereal to your hand.
/// </summary>
public sealed class IsaacTarotStarsReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 17;
	public override string TarotId => "the_stars_reversed";
	public override string IconFileName => "the_stars_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DeepSkyBlue);
		int added = await ConsumableHelpers.GrantRandomRareAttackAndSkillEtherealAsync(choiceContext, Owner);
		return added > 0;
	}
}
