using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Get Out of Jail Free Card: Cleanse all player debuffs, exhaust Curse/Status cards in hand,
/// and Stun all non-Boss enemies (Bosses deal 50% less attack damage for 1 turn instead).
/// </summary>
public sealed class IsaacCardGetOutOfJail : IsaacStandardCardConsumable
{
	public override string IconFileName => "get_out_of_jail";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;
	public override TargetType TargetType => TargetType.Self;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<GetOutOfJailBossDebuffPower>(1m)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightGoldenrod);

		List<PowerModel> debuffs = Owner.Creature.Powers
			.Where((PowerModel p) => p.Type == PowerType.Debuff)
			.ToList();
		foreach (PowerModel debuff in debuffs)
		{
			await PowerCmd.Remove(debuff);
		}

		List<CardModel> restrictedCards = PileType.Hand.GetPile(Owner).Cards
			.Where((CardModel c) => c.Type == CardType.Curse || c.Type == CardType.Status)
			.ToList();
		foreach (CardModel card in restrictedCards)
		{
			await CardCmd.Exhaust(choiceContext, card);
		}

		List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		bool isBoss = ConsumableHelpers.IsBossCombat(Owner);
		foreach (Creature enemy in enemies)
		{
			NCombatRoom.Instance?.PlaySplashVfx(enemy, Colors.LightGoldenrod);
			if (isBoss)
			{
				await ConsumableHelpers.ApplyPowerAsync<GetOutOfJailBossDebuffPower>(
					choiceContext,
					enemy,
					base.DynamicVars["GetOutOfJailBossDebuffPower"].BaseValue,
					Owner.Creature);
			}
			else
			{
				await CreatureCmd.Stun(enemy);
			}
		}

		return true;
	}
}
