using System;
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
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Cards;

/// <summary>
/// Suicide King: Non-lethally lose 50% of current HP; gain 3 Energy, 3 Strength, and 30 Block.
/// </summary>
public sealed class IsaacCardSuicideKing : IsaacStandardCardConsumable
{
	public override string IconFileName => "suicide_king";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new EnergyVar(3),
		new PowerVar<StrengthPower>(3m),
		new BlockVar(30m, ValueProp.Unpowered)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>()
	};

	protected override bool CanUseAdditionalCheck()
	{
		return Owner.Creature.CurrentHp > 1;
	}

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		int currentHp = Owner.Creature.CurrentHp;
		if (currentHp <= 1)
		{
			return false;
		}
		int hpLoss = Math.Min(currentHp - 1, Math.Max(1, (int)Math.Ceiling(currentHp * 0.50)));
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.DarkRed);
		await ConsumableHelpers.LoseHpNonLethalAsync(choiceContext, Owner.Creature, hpLoss);
		await ConsumableHelpers.GainEnergyAsync(Owner, base.DynamicVars.Energy.BaseValue);
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, base.DynamicVars.Strength.BaseValue, Owner.Creature);
		await ConsumableHelpers.GainBlockAsync(Owner.Creature, base.DynamicVars.Block.BaseValue);
		return true;
	}
}
