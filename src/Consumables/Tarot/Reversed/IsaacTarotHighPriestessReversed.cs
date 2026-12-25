using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// II - The High Priestess?: Mom's foot stomps 3 times, dealing 12 damage to a random enemy each time.
/// </summary>
public sealed class IsaacTarotHighPriestessReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 2;
	public override string TarotId => "the_high_priestess_reversed";
	public override string IconFileName => "the_high_priestess_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(12m, ValueProp.Unpowered),
		new IntVar("Hits", 3)
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<Creature> initial = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		if (initial.Count == 0)
		{
			return false;
		}
		Rng rng = ConsumableHelpers.GetDeterministicRng(Owner);
		DamageVar damage = base.DynamicVars.Damage;
		int hits = base.DynamicVars["Hits"].IntValue;
		for (int i = 0; i < hits; i++)
		{
			List<Creature> alive = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
			if (alive.Count == 0)
			{
				break;
			}
			Creature victim = rng.NextItem(alive);
			await RelicPresentationHelper.PlayMomsFootStompAsync(
				victim,
				() => ConsumableHelpers.DamageSingleAsync(choiceContext, Owner.Creature, victim, damage.BaseValue, damage.Props),
				footScale: 2.15f,
				holdSeconds: 0.14f,
				shadowLeadSeconds: 0.24f,
				playVox: i == 0);
		}
		return true;
	}
}
