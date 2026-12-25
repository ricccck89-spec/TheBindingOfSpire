using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Random;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Eden: Gain 1 random strong positive effect and 1 random negative effect.
/// </summary>
public sealed class IsaacSoulOfEden : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_eden";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>(),
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.MediumAquamarine);
		Rng rng = ConsumableHelpers.GetDeterministicRng(Owner);
		int posRoll = rng.NextInt(0, 4);
		switch (posRoll)
		{
		case 0:
			await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, 3m, Owner.Creature);
			break;
		case 1:
			await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, 3m, Owner.Creature);
			break;
		case 2:
			await ConsumableHelpers.GainEnergyAsync(Owner, 3m);
			await ConsumableHelpers.DrawCardsAsync(choiceContext, Owner, 3m);
			break;
		default:
			await ConsumableHelpers.GainBlockAsync(Owner.Creature, 25m);
			await ConsumableHelpers.HealAsync(Owner.Creature, 15m);
			break;
		}

		int negRoll = rng.NextInt(0, 4);
		switch (negRoll)
		{
		case 0:
			await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, Owner.Creature, 2m, Owner.Creature);
			break;
		case 1:
			await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(choiceContext, Owner.Creature, 2m, Owner.Creature);
			break;
		case 2:
			await ConsumableHelpers.LoseHpNonLethalAsync(choiceContext, Owner.Creature, 8);
			break;
		default:
			await ConsumableHelpers.ApplyPowerAsync<PillTearsDownPower>(choiceContext, Owner.Creature, 1m, Owner.Creature);
			break;
		}
		return true;
	}
}
