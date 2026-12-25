using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Liberty Cap (Isaac Trinket #32): At the start of each combat, randomly grants Strength, Dexterity, or Block (deterministic per-combat RNG).
/// </summary>
public sealed class LibertyCapTrinket : TrinketEffectBase
{
	public const string TrinketId = "liberty_cap";
	public const int StatBonus = 1;
	public const int BlockBonus = 8;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_LIBERTY_CAP.title",
			descriptionLocKey: "ISAAC_TRINKET_LIBERTY_CAP.description",
			iconFileName: "trinket_liberty_cap.png",
			rarity: TrinketRarity.Common,
			tags: new[] { TrinketTags.Combat, TrinketTags.Luck },
			effectFactory: () => new LibertyCapTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int stat = state?.IsGolden == true ? StatBonus * 2 : StatBonus;
		int block = state?.IsGolden == true ? BlockBonus * 2 : BlockBonus;
		descLoc.Add("Stat", stat);
		descLoc.Add("Block", block);
	}

	public override async Task OnBattleStart(Player player, ICombatState combatState, TrinketRuntimeState state)
	{
		if (player.Creature.IsDead)
		{
			return;
		}
		int stat = state.IsGolden ? StatBonus * 2 : StatBonus;
		int block = state.IsGolden ? BlockBonus * 2 : BlockBonus;
		Rng rng = CreateDeterministicRng(player);
		int roll = rng.NextInt(0, 3);
		NTopBarTrinketPatch.FlashIfLocal(player);
		switch (roll)
		{
			case 0:
				await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), player.Creature, stat, player.Creature, null);
				break;
			case 1:
				await PowerCmd.Apply<DexterityPower>(new ThrowingPlayerChoiceContext(), player.Creature, stat, player.Creature, null);
				break;
			default:
				await CreatureCmd.GainBlock(player.Creature, block, ValueProp.Unpowered, null, fast: true);
				break;
		}
	}

	private static Rng CreateDeterministicRng(Player player)
	{
		ulong seed = (ulong)(
			(long)player.RunState.Rng.Seed
			+ (long)player.RunState.GetPlayerSlotIndex(player) * 37L
			+ (long)StringHelper.GetDeterministicHashCode("isaac_trinket_liberty_cap")
			+ player.RunState.CurrentActIndex * 1000003L
			+ player.RunState.TotalFloor * 7919L
			+ (player.RunState.CurrentMapCoord?.row ?? 0) * 19L
			+ (player.RunState.CurrentMapCoord?.col ?? 0) * 137L);
		return new Rng(seed);
	}
}
