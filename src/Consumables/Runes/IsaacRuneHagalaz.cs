using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Utils;
using Godot;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Consumables.Runes;

/// <summary>
/// Hagalaz: Deal 10 damage to ALL enemies, remove all Buff powers from them, and gain 3 Block per Buff removed.
/// </summary>
public sealed class IsaacRuneHagalaz : IsaacRuneConsumable
{
	public override string IconFileName => "rune_hagalaz";
	public override ConsumableUsageScope UsageScope => ConsumableUsageScope.CombatOnly;
	public override PotionRarity Rarity => PotionRarity.Common;
	public override string? EmbeddedUseSfx => AudioClipIds.ROCK_CRUMBLE_0;

	protected override IEnumerable<DynamicVar> CanonicalVars => new DynamicVar[]
	{
		new DamageVar(10m, ValueProp.Unpowered),
		new BlockVar(3m, ValueProp.Unpowered)
	};

	protected override async Task<bool> OnExecuteAsync(PlayerChoiceContext choiceContext, Creature? target)
	{
		NCombatRoom.Instance?.PlaySplashVfx(Owner.Creature, Colors.SlateGray);
		DamageVar damage = base.DynamicVars.Damage;
		await ConsumableHelpers.DamageAllEnemiesAsync(choiceContext, Owner.Creature, damage.BaseValue, damage.Props);

		int removedCount = 0;
		foreach (Creature enemy in ConsumableHelpers.GetAliveHittableEnemies(Owner.Creature))
		{
			List<PowerModel> buffs = enemy.Powers
				.Where((PowerModel p) => p.Type == PowerType.Buff)
				.ToList();
			foreach (PowerModel buff in buffs)
			{
				await PowerCmd.Remove(buff);
				removedCount++;
			}
		}

		if (removedCount > 0)
		{
			decimal blockPerBuff = base.DynamicVars.Block.BaseValue;
			await ConsumableHelpers.GainBlockAsync(Owner.Creature, blockPerBuff * removedCount);
		}
		return true;
	}
}
