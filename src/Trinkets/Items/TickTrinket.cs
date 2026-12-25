using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// The Tick (Isaac Trinket #53): Entering an Elite or Boss combat heals HP and strips a percentage of all enemies' current HP.
/// </summary>
public sealed class TickTrinket : TrinketEffectBase
{
	public const string TrinketId = "tick";
	public const int HealAmount = 5;
	public const int HpLossPercent = 10;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_TICK.title",
			descriptionLocKey: "ISAAC_TRINKET_TICK.description",
			iconFileName: "trinket_tick.png",
			rarity: TrinketRarity.Rare,
			tags: new[] { TrinketTags.Offense, TrinketTags.Exploration },
			effectFactory: () => new TickTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int heal = state?.IsGolden == true ? HealAmount * 2 : HealAmount;
		int pct = state?.IsGolden == true ? 15 : HpLossPercent;
		descLoc.Add("Heal", heal);
		descLoc.Add("Percent", pct);
	}

	public override async Task OnBattleStart(Player player, ICombatState combatState, TrinketRuntimeState state)
	{
		RoomType? roomType = player.RunState?.CurrentRoom?.RoomType;
		if (roomType != RoomType.Elite && roomType != RoomType.Boss)
		{
			return;
		}
		int heal = state.IsGolden ? HealAmount * 2 : HealAmount;
		int pct = state.IsGolden ? 15 : HpLossPercent;
		NTopBarTrinketPatch.FlashIfLocal(player);
		if (!player.Creature.IsDead && player.Creature.CurrentHp < player.Creature.MaxHp)
		{
			await CreatureCmd.Heal(player.Creature, heal);
		}
		List<Creature> enemies = combatState.HittableEnemies.Where((Creature e) => e != null && e.IsAlive && e.CurrentHp > 0).ToList();
		foreach (Creature enemy in enemies)
		{
			int loss = Math.Max(1, (int)Math.Floor(enemy.CurrentHp * pct / 100m));
			await CreatureCmd.Damage(new ThrowingPlayerChoiceContext(), enemy, loss, ValueProp.Unblockable | ValueProp.Unpowered, player.Creature, null, null);
		}
	}
}
