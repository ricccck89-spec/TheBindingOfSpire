using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// VIII - Justice: Grant 1 random resource with equal probability (25% Gold / 25% Energy / 25% Draw / 25% Block).
/// </summary>
public sealed class IsaacTarotJustice : IsaacTarotConsumable
{
	public override int ArcanaNumber => 8;
	public override string TarotId => "justice";
	public override string IconFileName => "justice";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
		await ConsumableHelpers.TriggerJusticeRandomResourceAsync(choiceContext, Owner);
		return true;
	}
}
