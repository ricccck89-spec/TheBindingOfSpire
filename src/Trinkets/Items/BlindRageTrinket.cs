using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Blind Rage (Isaac Trinket #81): Extended invincibility frames — the first time you take unblocked damage each combat, gain Block.
/// </summary>
public sealed class BlindRageTrinket : TrinketEffectBase
{
	public const string TrinketId = "blind_rage";
	public const int BonusBlock = 12;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_BLIND_RAGE.title",
			descriptionLocKey: "ISAAC_TRINKET_BLIND_RAGE.description",
			iconFileName: "trinket_blind_rage.png",
			rarity: TrinketRarity.Common,
			tags: new[] { TrinketTags.Defense, TrinketTags.Combat },
			effectFactory: () => new BlindRageTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int block = state?.IsGolden == true ? BonusBlock * 2 : BonusBlock;
		descLoc.Add("Block", block);
	}

	public override async Task OnPlayerDamaged(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource, TrinketRuntimeState state)
	{
		if (combatState == null || result.UnblockedDamage <= 0 || player.Creature.IsDead)
		{
			return;
		}
		if (state.GetCombat("triggered") != 0)
		{
			return;
		}
		state.SetCombat("triggered", 1);
		int block = state.IsGolden ? BonusBlock * 2 : BonusBlock;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await CreatureCmd.GainBlock(player.Creature, block, ValueProp.Unpowered, null, fast: true);
	}
}
