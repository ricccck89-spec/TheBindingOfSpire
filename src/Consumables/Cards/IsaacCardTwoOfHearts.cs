using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// 2 of Hearts: Heal 20 HP.
/// </summary>
public sealed class IsaacCardTwoOfHearts : IsaacStandardCardConsumable
{
	public override string IconFileName => "two_of_hearts";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[] { new HealVar(20m) };

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (CombatManager.Instance.IsInProgress)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Crimson);
		}
		await ConsumableHelpers.HealAsync(Owner.Creature, base.DynamicVars.Heal.BaseValue);
		return true;
	}
}
