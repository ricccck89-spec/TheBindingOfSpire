using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Bloody Penny (Isaac Trinket #49): Whenever you gain Gold, heal HP.
/// </summary>
public sealed class BloodyPennyTrinket : TrinketEffectBase
{
	public const string TrinketId = "bloody_penny";
	public const int HealPerGoldGain = 2;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_BLOODY_PENNY.title",
			descriptionLocKey: "ISAAC_TRINKET_BLOODY_PENNY.description",
			iconFileName: "trinket_bloody_penny.png",
			rarity: TrinketRarity.Common,
			tags: new[] { TrinketTags.Economy, TrinketTags.Defense },
			effectFactory: () => new BloodyPennyTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int heal = state?.IsGolden == true ? HealPerGoldGain * 2 : HealPerGoldGain;
		descLoc.Add("Heal", heal);
	}

	public override async Task OnGoldGained(Player player, TrinketRuntimeState state)
	{
		if (player.Creature.IsDead || player.Creature.CurrentHp >= player.Creature.MaxHp)
		{
			return;
		}
		int heal = state.IsGolden ? HealPerGoldGain * 2 : HealPerGoldGain;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await CreatureCmd.Heal(player.Creature, heal);
	}
}
