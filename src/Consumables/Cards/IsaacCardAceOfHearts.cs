using System;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Ace of Hearts: Heal 50% of Max HP (rounded up).
/// </summary>
public sealed class IsaacCardAceOfHearts : IsaacStandardCardConsumable
{
	public override string IconFileName => "ace_of_hearts";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (CombatManager.Instance.IsInProgress)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DeepPink);
		}
		decimal amount = Math.Max(1m, Math.Ceiling(Owner.Creature.MaxHp * 0.50m));
		await ConsumableHelpers.HealAsync(Owner.Creature, amount);
		return true;
	}
}
