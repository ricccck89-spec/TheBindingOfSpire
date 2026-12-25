using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// III - The Empress?: Gain 2 Strength, 2 Dexterity, and 2 Weak for 2 turns.
/// </summary>
public sealed class IsaacTarotEmpressReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 3;
	public override string TarotId => "the_empress_reversed";
	public override string IconFileName => "the_empress_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<StrengthPower>(2m),
		new PowerVar<DexterityPower>(2m),
		new PowerVar<WeakPower>(2m),
		new IntVar("Turns", 2)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<DexterityPower>(),
		HoverTipFactory.FromPower<WeakPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		int str = base.DynamicVars.Strength.IntValue;
		int dex = base.DynamicVars.Dexterity.IntValue;
		int weak = base.DynamicVars["WeakPower"].IntValue;
		int turns = base.DynamicVars["Turns"].IntValue;
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.IndianRed);
		await ConsumableHelpers.ApplyPowerAsync<StrengthPower>(choiceContext, Owner.Creature, str, Owner.Creature);
		await ConsumableHelpers.ApplyPowerAsync<DexterityPower>(choiceContext, Owner.Creature, dex, Owner.Creature);
		await ConsumableHelpers.ApplyPowerAsync<WeakPower>(choiceContext, Owner.Creature, weak, Owner.Creature);
		TarotEmpressReversedPower? tracker = await PowerCmd.Apply<TarotEmpressReversedPower>(choiceContext, Owner.Creature, turns, Owner.Creature, null);
		if (tracker != null)
		{
			tracker.RegisterGrant(turns, str, dex);
			if (tracker.Amount != turns)
			{
				await PowerCmd.ModifyAmount(choiceContext, tracker, turns - tracker.Amount, Owner.Creature, null, silent: true);
			}
		}
		return true;
	}
}
