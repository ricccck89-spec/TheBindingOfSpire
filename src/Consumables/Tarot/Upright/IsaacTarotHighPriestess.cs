using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// II - The High Priestess: Mom's foot stomps the enemy with the highest HP for 30 damage.
/// </summary>
public sealed class IsaacTarotHighPriestess : IsaacTarotConsumable
{
	public override int ArcanaNumber => 2;
	public override string TarotId => "the_high_priestess";
	public override string IconFileName => "the_high_priestess";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(30m, ValueProp.Unpowered)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetHighestHpEnemy(Owner.Creature) != null;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		Creature? highest = ConsumableHelpers.GetHighestHpEnemy(Owner.Creature);
		if (highest == null)
		{
			return false;
		}
		DamageVar damage = base.DynamicVars.Damage;
		await RelicPresentationHelper.PlayMomsFootStompAsync(highest, () =>
			ConsumableHelpers.DamageSingleAsync(choiceContext, Owner.Creature, highest, damage.BaseValue, damage.Props));
		return true;
	}
}
