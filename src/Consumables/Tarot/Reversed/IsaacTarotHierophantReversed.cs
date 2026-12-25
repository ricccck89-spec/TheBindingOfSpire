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

namespace BindingOfTheSpire.Consumables.Tarot.Reversed;

/// <summary>
/// V - The Hierophant?: Gain 2 Buffer (prevents the next 2 instances of HP loss).
/// </summary>
public sealed class IsaacTarotHierophantReversed : IsaacTarotConsumable
{
	public override int ArcanaNumber => 5;
	public override string TarotId => "the_hierophant_reversed";
	public override string IconFileName => "the_hierophant_reversed";
	public override bool IsReversed => true;
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Uncommon;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<BufferPower>(2m)
	};

	public override IEnumerable<IHoverTip> ExtraHoverTips => new IHoverTip[]
	{
		HoverTipFactory.FromPower<BufferPower>()
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SteelBlue);
		await ConsumableHelpers.ApplyPowerAsync<BufferPower>(choiceContext, Owner.Creature, base.DynamicVars["BufferPower"].BaseValue, Owner.Creature);
		return true;
	}
}
