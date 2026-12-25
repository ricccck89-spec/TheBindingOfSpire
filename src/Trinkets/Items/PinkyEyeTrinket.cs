using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Pinky Eye (Isaac Trinket #30): Unblocked attack damage applies Poison to the target.
/// </summary>
public sealed class PinkyEyeTrinket : TrinketEffectBase
{
	public const string TrinketId = "pinky_eye";
	public const int PoisonAmount = 2;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_PINKY_EYE.title",
			descriptionLocKey: "ISAAC_TRINKET_PINKY_EYE.description",
			iconFileName: "trinket_pinky_eye.png",
			rarity: TrinketRarity.Common,
			tags: new[] { TrinketTags.Offense, TrinketTags.Combat },
			effectFactory: () => new PinkyEyeTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int poison = state?.IsGolden == true ? PoisonAmount * 2 : PoisonAmount;
		descLoc.Add("Poison", poison);
	}

	public override async Task OnDamageGiven(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource, TrinketRuntimeState state)
	{
		if (dealer != player.Creature || !props.HasFlag(ValueProp.Move) || result.UnblockedDamage <= 0)
		{
			return;
		}
		if (target == null || !target.IsAlive || target.Side == player.Creature.Side)
		{
			return;
		}
		int poison = state.IsGolden ? PoisonAmount * 2 : PoisonAmount;
		NTopBarTrinketPatch.FlashIfLocal(player);
		await PowerCmd.Apply<PoisonPower>(choiceContext, target, poison, player.Creature, null);
	}
}
