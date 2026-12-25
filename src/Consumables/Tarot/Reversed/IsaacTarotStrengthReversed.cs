using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// XI - Strength?: Apply 2 Weak and 2 Vulnerable to ALL enemies.
/// </summary>
public sealed class IsaacTarotStrengthReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 11;
	public override string TarotId => "strength_reversed";
	public override string IconFileName => "strength_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override TargetType TargetType => TargetType.AllEnemies;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<WeakPower>(2m),
		new PowerVar<VulnerablePower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<WeakPower>(),
		HoverTipFactory.FromPower<VulnerablePower>()
	};

	protected override bool CanUseAdditionalCheck()
	{
		return ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature).Count > 0;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		List<Creature> enemies = ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature);
		if (enemies.Count == 0)
		{
			return false;
		}
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.MediumPurple);
		decimal weak = base.DynamicVars["WeakPower"].BaseValue;
		decimal vuln = base.DynamicVars["VulnerablePower"].BaseValue;
		foreach (Creature enemy in enemies)
		{
			await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, enemy, weak, Owner.Creature);
			await ConsumableHelpers.ApplyPowerAsync<VulnerablePower>(choiceContext, enemy, vuln, Owner.Creature);
		}
		return true;
	}
}
