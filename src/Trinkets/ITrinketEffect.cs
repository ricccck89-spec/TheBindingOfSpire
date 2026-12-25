using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Trinkets;

public interface ITrinketEffect
{
	void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state);

	void OnEquip(Player player, TrinketRuntimeState state);

	void OnUnequip(Player player, TrinketRuntimeState state);

	Task OnBattleStart(Player player, ICombatState combatState, TrinketRuntimeState state);

	Task OnBattleVictory(Player player, CombatRoom room, TrinketRuntimeState state);

	Task OnBattleEnd(Player player, CombatRoom room, TrinketRuntimeState state);

	Task OnTurnStart(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state);

	Task OnTurnEnd(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state);

	Task OnCardPlayed(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay, TrinketRuntimeState state);

	Task OnDamageGiven(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource, TrinketRuntimeState state);

	Task OnPlayerDamaged(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource, TrinketRuntimeState state);

	Task OnEnemyKilled(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, Creature enemy, CardModel? source, TrinketRuntimeState state);

	Task OnGoldGained(Player player, TrinketRuntimeState state);

	decimal ModifyGoldGained(Player player, decimal amount, TrinketRuntimeState state);

	decimal ModifyDamageAdditive(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state);

	decimal ModifyDamageMultiplicative(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state);

	Task OnPotionProcured(Player player, PotionModel potion, TrinketRuntimeState state);

	Task OnRoomEntered(Player player, AbstractRoom room, TrinketRuntimeState state);

	Task OnActEntered(Player player, TrinketRuntimeState state);

	int GetLuckBonus(Player player, TrinketRuntimeState state);
}
