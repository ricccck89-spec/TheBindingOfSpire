using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Cain: Gain 50 Gold; in combat, also add a temporary Ethereal Rare card to your hand.
/// </summary>
public sealed class IsaacSoulOfCain : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_cain";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.AnyTime;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new GoldVar(50)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		if (CombatManager.Instance.IsInProgress)
		{
			NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Gold);
		}
		await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		if (CombatManager.Instance.IsInProgress)
		{
			await ConsumableHelpers.AddTempRareCardAsync(choiceContext, Owner);
		}
		return true;
	}
}
