using System;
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

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XII - The Hanged Man: Gain 1 turn of Intangible and remove 50% of all enemies' current Block.
/// </summary>
public sealed class IsaacTarotHangedMan : IsaacTarotConsumable
{
	public override int ArcanaNumber => 12;
	public override string TarotId => "the_hanged_man";
	public override string IconFileName => "the_hanged_man";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<IntangiblePower>(1m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<IntangiblePower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.LightCyan);
		await ConsumableHelpers.ApplyPowerAsync<IntangiblePower>(
			choiceContext,
			Owner.Creature,
			base.DynamicVars["IntangiblePower"].BaseValue,
			Owner.Creature);

		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature))
		{
			if (enemy.Block > 0)
			{
				decimal lost = Math.Ceiling(enemy.Block * 0.5m);
				await CreatureCmd.LoseBlock(choiceContext, enemy, lost, Owner.Creature);
			}
		}
		return true;
	}
}
