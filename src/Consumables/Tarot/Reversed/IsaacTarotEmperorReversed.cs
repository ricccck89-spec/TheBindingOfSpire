using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// IV - The Emperor?: Deal 25 damage to ALL enemies; if at least one enemy dies, gain 30 Gold.
/// </summary>
public sealed class IsaacTarotEmperorReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 4;
	public override string TarotId => "the_emperor_reversed";
	public override string IconFileName => "the_emperor_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override TargetType TargetType => TargetType.AllEnemies;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(25m, ValueProp.Unpowered),
		new GoldVar(30)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<Creature> aliveBefore = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkGoldenrod);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);
		bool killedAny = aliveBefore.Any((Creature e) => !e.IsAlive);
		if (killedAny)
		{
			await ConsumableHelpers.GainGoldAsync(Owner, base.DynamicVars.Gold.BaseValue);
		}
		return true;
	}
}
