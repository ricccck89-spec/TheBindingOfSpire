using System.Threading.Tasks;
using BindingOfTheSpire.Patches;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;

namespace BindingOfTheSpire.Trinkets.Items;

/// <summary>
/// Cancer (Isaac Trinket #39): Rapid-fire tempo — every 4 Attack cards played in combat draws 1 card and grants 1 Energy (once per turn, twice if Golden).
/// </summary>
public sealed class CancerTrinket : TrinketEffectBase
{
	public const string TrinketId = "cancer";
	public const int AttacksRequired = 4;

	public static TrinketDefinition CreateDefinition()
	{
		return new TrinketDefinition(
			id: TrinketId,
			titleLocKey: "ISAAC_TRINKET_CANCER.title",
			descriptionLocKey: "ISAAC_TRINKET_CANCER.description",
			iconFileName: "trinket_cancer.png",
			rarity: TrinketRarity.Rare,
			tags: new[] { TrinketTags.Offense, TrinketTags.Combat },
			effectFactory: () => new CancerTrinket());
	}

	public override void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
		int maxPerTurn = state?.IsGolden == true ? 2 : 1;
		descLoc.Add("Attacks", AttacksRequired);
		descLoc.Add("MaxTriggers", maxPerTurn);
	}

	public override async Task OnCardPlayed(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay, TrinketRuntimeState state)
	{
		if (cardPlay?.Card?.Owner != player || cardPlay.Card.Type != CardType.Attack)
		{
			return;
		}
		int maxPerTurn = state.IsGolden ? 2 : 1;
		string turnKey = $"triggers_r{combatState.RoundNumber}";
		int triggeredThisTurn = state.GetCombat(turnKey);
		if (triggeredThisTurn >= maxPerTurn)
		{
			return;
		}

		int count = state.IncrementCombat("attack_count");
		if (count >= AttacksRequired)
		{
			state.SetCombat("attack_count", count - AttacksRequired);
			state.SetCombat(turnKey, triggeredThisTurn + 1);
			NTopBarTrinketPatch.FlashIfLocal(player);
			await PlayerCmd.GainEnergy(1m, player);
			await CardPileCmd.Draw(choiceContext, 1, player);
		}
	}
}
