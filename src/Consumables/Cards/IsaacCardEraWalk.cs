using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Era Walk: Apply 2 Weak to ALL enemies and gain 2 Dexterity for 2 turns.
/// </summary>
public sealed class IsaacCardEraWalk : IsaacStandardCardConsumable
{
	public override string IconFileName => "era_walk";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(2m),
		new PowerVar<DexterityPower>(2m),
		new IntVar("Turns", 2)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.FromPower<DexterityPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.Violet);
		decimal weak = base.DynamicVars["WeakPower"].BaseValue;
		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature))
		{
			await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, enemy, weak, Owner.Creature);
		}
		await ConsumableHelpers.ApplyTemporaryStatsAsync(
			choiceContext,
			Owner.Creature,
			base.DynamicVars["Turns"].IntValue,
			0,
			base.DynamicVars.Dexterity.IntValue);
		return true;
	}
}
