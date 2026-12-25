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

/// <summary>
/// Base class for trinket effects providing no-op defaults for all supported lifecycle and gameplay hooks.
/// </summary>
public abstract class TrinketEffectBase : ITrinketEffect
{
	public virtual void PopulateDescriptionVars(LocString descLoc, Player? owner, TrinketRuntimeState? state)
	{
	}

	public virtual void OnEquip(Player player, TrinketRuntimeState state)
	{
	}

	public virtual void OnUnequip(Player player, TrinketRuntimeState state)
	{
	}

	public virtual Task OnBattleStart(Player player, ICombatState combatState, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnBattleVictory(Player player, CombatRoom room, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnBattleEnd(Player player, CombatRoom room, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnTurnStart(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnTurnEnd(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnCardPlayed(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnDamageGiven(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, Creature? dealer, DamageResult result, ValueProp props, Creature target, CardModel? cardSource, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnPlayerDamaged(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, DamageResult result, ValueProp props, Creature? dealer, CardModel? cardSource, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnEnemyKilled(Player player, ICombatState? combatState, PlayerChoiceContext choiceContext, Creature enemy, CardModel? source, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnGoldGained(Player player, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual decimal ModifyGoldGained(Player player, decimal amount, TrinketRuntimeState state) => amount;

	public virtual decimal ModifyDamageAdditive(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state) => 0m;

	public virtual decimal ModifyDamageMultiplicative(Player player, Creature? target, decimal amount, ValueProp props, Creature? dealer, CardModel? cardSource, CardPlay? cardPlay, TrinketRuntimeState state) => 1m;

	public virtual Task OnPotionProcured(Player player, PotionModel potion, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnRoomEntered(Player player, AbstractRoom room, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual Task OnActEntered(Player player, TrinketRuntimeState state) => Task.CompletedTask;

	public virtual int GetLuckBonus(Player player, TrinketRuntimeState state) => 0;
}
