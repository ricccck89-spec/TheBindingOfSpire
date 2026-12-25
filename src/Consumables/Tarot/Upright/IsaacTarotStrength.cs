using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Upright;

/// <summary>
/// XI - Strength: Gain 3 Strength and +2 temporary Max HP for this combat.
/// </summary>
public sealed class IsaacTarotStrength : IsaacTarotConsumable
{
	public override int ArcanaNumber => 11;
	public override string TarotId => "strength";
	public override string IconFileName => "strength";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(3m),
		new MaxHpVar(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.OrangeRed);
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
		decimal tempMaxHp = base.DynamicVars.MaxHp.BaseValue;
		await ConsumableHelpers.GainMaxHpAsync(Owner.Creature, tempMaxHp);
		await ConsumableHelpers.ApplyPowerAsync<TarotTempMaxHpPower>(choiceContext, Owner.Creature, tempMaxHp, Owner.Creature);
		return true;
	}
}
