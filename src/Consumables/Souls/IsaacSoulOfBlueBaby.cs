using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of ???: Apply 8 Poison and 2 distinct random debuffs (Weak, Vulnerable, or -2 Strength) to ALL enemies.
/// </summary>
public sealed class IsaacSoulOfBlueBaby : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_bluebaby";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<PoisonPower>(8m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<PoisonPower>(),
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.FromPower<VulnerablePower>(),
		HoverTipFactory.FromPower<StrengthPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.CadetBlue);
		decimal poison = base.DynamicVars["PoisonPower"].BaseValue;
		Rng rng = ConsumableHelpers.GetDeterministicRng(Owner);
		List<int> debuffPool = new List<int> { 0, 1, 2 };
		int firstIdx = rng.NextInt(debuffPool.Count);
		int debuffA = debuffPool[firstIdx];
		debuffPool.RemoveAt(firstIdx);
		int debuffB = debuffPool[rng.NextInt(debuffPool.Count)];

		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature))
		{
			await ConsumableHelpers.ApplyPowerAsync<PoisonPower>(choiceContext, enemy, poison, Owner.Creature);
			foreach (int d in new[] { debuffA, debuffB })
			{
				switch (d)
				{
				case 0:
					await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, enemy, 2m, Owner.Creature);
					break;
				case 1:
					await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(choiceContext, enemy, 2m, Owner.Creature);
					break;
				default:
					await PowerCmd.Apply<StrengthPower>(choiceContext, enemy, -2m, Owner.Creature, null);
					break;
				}
			}
		}
		return true;
	}
}
