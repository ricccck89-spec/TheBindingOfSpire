using System.Collections.Generic;
using System.Threading.Tasks;
using BindingOfTheSpire.Powers;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace BindingOfTheSpire.Consumables.Souls;

/// <summary>
/// Soul of Lazarus: Prevent the first fatal hit this combat, healing 30% Max HP and gaining 20 Block.
/// </summary>
public sealed class IsaacSoulOfLazarus : IsaacSoulStoneConsumable
{
	public override string IconFileName => "soul_lazarus";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Rare;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new PowerVar<SoulOfLazarusPower>(1m)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.IndianRed);
		await ConsumableHelpers.ApplyPowerAsync<SoulOfLazarusPower>(choiceContext, Owner.Creature, base.DynamicVars["SoulOfLazarusPower"].BaseValue, Owner.Creature);
		return true;
	}
}
