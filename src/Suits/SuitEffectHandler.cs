using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Commands;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Consumables.Pills;
using BindingOfTheSpire.Pets;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Suits;

/// <summary>
/// Centralized combat and run-level effect engine for all 12 Binding of Isaac transformations.
/// All per-combat and per-turn counters are isolated per player NetId for deterministic multiplayer safety.
/// </summary>
public static class SuitEffectHandler
{
	private sealed class PlayerCombatSuitState
	{
		public int GuppyFliesSpawnedThisTurn;
		public int BookwormAttacksThisTurn;
		public bool SeraphimBlockGrantedThisTurn;
		public bool LeviathanBurstUsedThisCombat;
		public int ConjoinedAttacksThisTurn;
		public int BeelzebubKillFliesThisTurn;
		public int SpiderRetaliationsThisTurn;
		public int YesMotherCardsPlayedThisCombat;
		public readonly HashSet<Creature> ConjoinedBuffedPets = [];
	}

	private static readonly Dictionary<ulong, PlayerCombatSuitState> CombatStates = new();
	private static bool _isSuitBonusDamage;

	private static PlayerCombatSuitState GetState(Player player)
	{
		if (!CombatStates.TryGetValue(player.NetId, out PlayerCombatSuitState? state))
		{
			state = new PlayerCombatSuitState();
			CombatStates[player.NetId] = state;
		}
		return state;
	}

	public static void ResetAll()
	{
		CombatStates.Clear();
		_isSuitBonusDamage = false;
	}

	// =========================================================================
	// One-time Activation Rewards (only called on live activation, never on save rehydrate)
	// =========================================================================

	public static async Task OnSuitActivatedAsync(Player player, TransformationSet suit)
	{
		if (player?.Creature == null || player.Creature.IsDead)
		{
			return;
		}

		switch (suit.SuitId)
		{
			case SeraphimSuit.ID:
				await CreatureCmd.GainMaxHp(player.Creature, 10m);
				await SoulShieldCommand.GainSoulHeart(player, 15);
				break;

			case LeviathanSuit.ID:
				await SoulShieldCommand.GainSoulHeart(player, 12);
				break;

			case FunGuySuit.ID:
				await CreatureCmd.GainMaxHp(player.Creature, 12m);
				int missing = Math.Max(0, player.Creature.MaxHp - player.Creature.CurrentHp);
				if (missing > 0)
				{
					await CreatureCmd.Heal(player.Creature, missing);
				}
				break;

			case SpunSuit.ID:
				await GrantRandomPositivePillAsync(player);
				break;
		}
	}

	private static async Task GrantRandomPositivePillAsync(Player player)
	{
		PillSystemManager.EnsureRunMappingInitialized(player.RunState);

		List<ConsumableDefinition> allPills = ConsumableRegistry.All
			.Where(d => d.Category == ConsumableCategory.Pill)
			.ToList();
		if (allPills.Count == 0)
		{
			return;
		}

		List<ConsumableDefinition> positivePills = [];
		foreach (ConsumableDefinition def in allPills)
		{
			if (ModelDb.GetById<PotionModel>(ModelDb.GetId(def.ModelType)) is IsaacPillConsumable pill)
			{
				PillEffectDefinition? effect = PillSystemManager.GetEffectForColor(pill.PillColor);
				if (effect?.Polarity == PillPolarity.Positive)
				{
					positivePills.Add(def);
				}
			}
		}

		List<ConsumableDefinition> pool = positivePills.Count > 0 ? positivePills : allPills;
		Rng rng = player.RunState.Rng.TreasureRoomRelics;
		ConsumableDefinition picked = pool[rng.NextInt(pool.Count)];
		if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
		{
			await ConsumableManager.TryGrantConsumableAsync(player, mut);
		}
	}

	// =========================================================================
	// Combat Lifecycle
	// =========================================================================

	public static async Task OnBeforeCombatStartAsync(Player player, ICombatState combatState)
	{
		PlayerCombatSuitState state = new();
		CombatStates[player.NetId] = state;

		PlayerChoiceContext ctx = new ThrowingPlayerChoiceContext();
		Creature creature = player.Creature;

		// 1. Guppy: +2 Flight
		if (TransformationTracker.IsActive(FelineTransformation.ID, player))
		{
			await PowerCmd.Apply<FlightPower>(ctx, creature, 2m, creature, null);
		}

		// 3. Seraphim: +2 Flight, +6 Soul Heart
		if (TransformationTracker.IsActive(SeraphimSuit.ID, player))
		{
			await PowerCmd.Apply<FlightPower>(ctx, creature, 2m, creature, null);
			await SoulShieldCommand.GainSoulHeart(player, 6);
		}

		// 4. Leviathan: +2 Flight, +2 Strength
		if (TransformationTracker.IsActive(LeviathanSuit.ID, player))
		{
			await PowerCmd.Apply<FlightPower>(ctx, creature, 2m, creature, null);
			await PowerCmd.Apply<StrengthPower>(ctx, creature, 2m, creature, null);
		}

		// 5. Conjoined: +2 Strength to all player pets/familiars
		if (TransformationTracker.IsActive(ConjoinedSuit.ID, player))
		{
			foreach (Creature ally in combatState.Allies.Where(a => a.IsAlive && a.PetOwner == player).ToList())
			{
				await ApplyConjoinedPetBuffAsync(player, ally, state, ctx);
			}
		}

		// 6. Beelzebub: +2 Flight, summon 2 Blue Flies, Weak 2 to lowest-HP non-boss enemy
		if (TransformationTracker.IsActive(BeelzebubSuit.ID, player))
		{
			await PowerCmd.Apply<FlightPower>(ctx, creature, 2m, creature, null);
			await SpawnBlueFliesAsync(player, 2);

			bool isBossRoom = combatState.Encounter?.RoomType == RoomType.Boss;
			Creature? lowestNormal = combatState.HittableEnemies
				.Where(e => e.IsAlive && (!isBossRoom || e.Monster == null || combatState.HittableEnemies.Count() > 1))
				.OrderBy(e => e.CurrentHp)
				.FirstOrDefault();
			if (!isBossRoom && lowestNormal != null)
			{
				await PowerCmd.Apply<WeakPower>(ctx, lowestNormal, 2m, creature, null);
			}
		}

		// 8. Fun Guy: +1 Strength, +1 Dexterity
		if (TransformationTracker.IsActive(FunGuySuit.ID, player))
		{
			await PowerCmd.Apply<StrengthPower>(ctx, creature, 1m, creature, null);
			await PowerCmd.Apply<DexterityPower>(ctx, creature, 1m, creature, null);
		}

		// 11. Spun: +3 Strength
		if (TransformationTracker.IsActive(SpunSuit.ID, player))
		{
			await PowerCmd.Apply<StrengthPower>(ctx, creature, 3m, creature, null);
		}
	}

	public static async Task OnCreatureAddedToCombatAsync(Creature addedCreature)
	{
		Player? owner = addedCreature?.PetOwner;
		if (owner == null || !owner.IsActiveForHooks || !addedCreature!.IsAlive)
		{
			return;
		}

		if (TransformationTracker.IsActive(ConjoinedSuit.ID, owner))
		{
			PlayerCombatSuitState state = GetState(owner);
			await ApplyConjoinedPetBuffAsync(owner, addedCreature, state, new ThrowingPlayerChoiceContext());
		}
	}

	private static async Task ApplyConjoinedPetBuffAsync(Player owner, Creature pet, PlayerCombatSuitState state, PlayerChoiceContext ctx)
	{
		if (!pet.IsAlive || !state.ConjoinedBuffedPets.Add(pet))
		{
			return;
		}

		await PowerCmd.Apply<StrengthPower>(ctx, pet, 2m, owner.Creature, null);
	}

	public static async Task OnTurnStartAsync(Player player, ICombatState combatState, PlayerChoiceContext choiceContext)
	{
		PlayerCombatSuitState state = GetState(player);
		state.GuppyFliesSpawnedThisTurn = 0;
		state.BookwormAttacksThisTurn = 0;
		state.SeraphimBlockGrantedThisTurn = false;
		state.ConjoinedAttacksThisTurn = 0;
		state.BeelzebubKillFliesThisTurn = 0;
		state.SpiderRetaliationsThisTurn = 0;

		int round = combatState.RoundNumber;
		Creature creature = player.Creature;

		if (round == 1)
		{
			// 2. BookWorm: Turn 1 draw +1
			if (TransformationTracker.IsActive(CodexTransformation.ID, player))
			{
				await CardPileCmd.Draw(choiceContext, 1m, player);
			}

			// 9. Super Bum: Turn 1 +1 Energy, +6 Soul Heart, +1 Draw
			if (TransformationTracker.IsActive(SuperBumSuit.ID, player))
			{
				await PlayerCmd.GainEnergy(1m, player);
				await SoulShieldCommand.GainSoulHeart(player, 6);
				await CardPileCmd.Draw(choiceContext, 1m, player);
			}

			// 11. Spun: Turn 1 +1 Energy, +1 Draw
			if (TransformationTracker.IsActive(SpunSuit.ID, player))
			{
				await PlayerCmd.GainEnergy(1m, player);
				await CardPileCmd.Draw(choiceContext, 1m, player);
			}
		}

		// 10. Bob: Apply 3 Poison to all enemies at start of each turn
		if (TransformationTracker.IsActive(BobSuit.ID, player))
		{
			List<Creature> enemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
			foreach (Creature enemy in enemies)
			{
				await PowerCmd.Apply<PoisonPower>(choiceContext, enemy, 3m, creature, null);
			}
		}

		// 12. Yes Mother?: Round 3 Mom's Foot stomp (20 AoE + 1 Weak)
		if (round == 3 && TransformationTracker.IsActive(YesMotherSuit.ID, player))
		{
			List<Creature> enemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
			if (enemies.Count > 0)
			{
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_MOM_STOMP, 0.72f);
				await DealBonusDamageAsync(choiceContext, enemies, 20m, ValueProp.Unpowered, creature);
				foreach (Creature enemy in enemies)
				{
					if (enemy.IsAlive)
					{
						await PowerCmd.Apply<WeakPower>(choiceContext, enemy, 1m, creature, null);
					}
				}
			}
		}
	}

	public static async Task OnTurnEndAsync(Player player, ICombatState combatState, PlayerChoiceContext choiceContext)
	{
		if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		// 6. Beelzebub: Summon 1 Blue Fly at end of turn
		if (TransformationTracker.IsActive(BeelzebubSuit.ID, player))
		{
			await SpawnBlueFliesAsync(player, 1);
		}

		// 7. Spider Baby: Drop mechanical spider for 6 damage + 2 random debuffs (Poison/Vuln/Weak)
		if (TransformationTracker.IsActive(SpiderBabySuit.ID, player))
		{
			List<Creature> enemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
			if (enemies.Count > 0)
			{
				Rng rng = player.RunState.Rng.CombatTargets;
				Creature target = enemies[rng.NextInt(enemies.Count)];
				await DealBonusDamageAsync(choiceContext, [target], 6m, ValueProp.Unpowered, player.Creature);

				if (target.IsAlive)
				{
					// Pick 2 distinct debuffs out of 3 deterministically
					int skipIndex = rng.NextInt(3);
					if (skipIndex != 0)
					{
						await PowerCmd.Apply<PoisonPower>(choiceContext, target, 1m, player.Creature, null);
					}
					if (skipIndex != 1)
					{
						await PowerCmd.Apply<VulnerablePower>(choiceContext, target, 1m, player.Creature, null);
					}
					if (skipIndex != 2)
					{
						await PowerCmd.Apply<WeakPower>(choiceContext, target, 1m, player.Creature, null);
					}
				}
			}
		}
	}

	// =========================================================================
	// Card Play, Damage Given, Damage Received, Kill, Heal, Shop, Potion Hooks
	// =========================================================================

	public static async Task OnCardPlayedAsync(Player player, ICombatState combatState, PlayerChoiceContext choiceContext, CardPlay cardPlay)
	{
		if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead || cardPlay?.Card == null)
		{
			return;
		}

		PlayerCombatSuitState state = GetState(player);

		// 5. Conjoined: First 2 Attack cards each turn fire 2 bonus homing tears (4 + min(6, familiar relics))
		if (cardPlay.Card.Type == CardType.Attack && TransformationTracker.IsActive(ConjoinedSuit.ID, player))
		{
			if (state.ConjoinedAttacksThisTurn < 2)
			{
				state.ConjoinedAttacksThisTurn++;
				int familiarCount = CountFamiliarRelics(player);
				decimal tearDmg = 4m + Math.Min(6, familiarCount);
				for (int i = 0; i < 2; i++)
				{
					List<Creature> alive = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
					if (alive.Count == 0)
					{
						break;
					}
					Creature target = alive[player.RunState.Rng.CombatTargets.NextInt(alive.Count)];
					await DealBonusDamageAsync(choiceContext, [target], tearDmg, ValueProp.Unpowered, player.Creature);
				}
			}
		}

		// 12. Yes Mother?: Every 4 cards played throws trailing Mom's Knife (12 + Strength dmg + 1 Vulnerable) at lowest-HP enemy
		if (TransformationTracker.IsActive(YesMotherSuit.ID, player))
		{
			state.YesMotherCardsPlayedThisCombat++;
			if (state.YesMotherCardsPlayedThisCombat >= 4)
			{
				state.YesMotherCardsPlayedThisCombat = 0;
				Creature? lowest = combatState.HittableEnemies
					.Where(e => e.IsAlive)
					.OrderBy(e => e.CurrentHp)
					.FirstOrDefault();
				if (lowest != null)
				{
					int str = player.Creature.GetPowerAmount<StrengthPower>();
					decimal knifeDmg = Math.Max(1m, 12m + str);
					RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_MOMS_KNIFE, 0.62f);
					await DealBonusDamageAsync(choiceContext, [lowest], knifeDmg, ValueProp.Unpowered, player.Creature);
					if (lowest.IsAlive)
					{
						await PowerCmd.Apply<VulnerablePower>(choiceContext, lowest, 1m, player.Creature, null);
					}
				}
			}
		}
	}

	public static async Task OnDamageGivenAsync(
		Player player,
		ICombatState combatState,
		PlayerChoiceContext choiceContext,
		Creature? dealer,
		DamageResult result,
		ValueProp props,
		Creature target,
		CardModel? cardSource)
	{
		if (_isSuitBonusDamage
			|| !CombatManager.Instance.IsInProgress
			|| dealer != player.Creature
			|| target == null
			|| target.Side != CombatSide.Enemy
			|| cardSource == null
			|| cardSource.Type != CardType.Attack
			|| props.HasFlag(ValueProp.Unpowered))
		{
			return;
		}

		PlayerCombatSuitState state = GetState(player);

		// 1. Guppy: 50% chance to spawn a Blue Fly on Attack card hit (max 3/turn)
		if (TransformationTracker.IsActive(FelineTransformation.ID, player)
			&& state.GuppyFliesSpawnedThisTurn < 3
			&& player.RunState.Rng.CombatCardGeneration.NextBool())
		{
			state.GuppyFliesSpawnedThisTurn++;
			await SpawnBlueFliesAsync(player, 1);
		}

		// 2. BookWorm: 1st Attack each turn, and every 2nd Attack after (1st, 3rd, 5th...) fires a 50% (min 6) piercing magic follow-up
		if (TransformationTracker.IsActive(CodexTransformation.ID, player))
		{
			state.BookwormAttacksThisTurn++;
			if (state.BookwormAttacksThisTurn == 1 || (state.BookwormAttacksThisTurn > 1 && (state.BookwormAttacksThisTurn - 1) % 2 == 0))
			{
				Creature? followTarget = target.IsAlive
					? target
					: combatState.HittableEnemies.Where(e => e.IsAlive).OrderBy(e => e.CurrentHp).FirstOrDefault();
				if (followTarget != null)
				{
					decimal dealt = Math.Max(0, result.TotalDamage + result.BlockedDamage);
					decimal bonusDmg = Math.Max(6m, Math.Floor(dealt * 0.5m));
					await DealBonusDamageAsync(choiceContext, [followTarget], bonusDmg, ValueProp.Unpowered | ValueProp.Unblockable, player.Creature);
				}
			}
		}
	}

	public static async Task OnPlayerDamagedAsync(
		Player player,
		ICombatState? combatState,
		PlayerChoiceContext choiceContext,
		DamageResult result,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		if (combatState == null || !CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		PlayerCombatSuitState state = GetState(player);

		// 4. Leviathan: First HP or Soul Heart loss per combat triggers Black Heart Burst (18 unblockable AoE + 2 Vulnerable)
		if (result.UnblockedDamage > 0
			&& !state.LeviathanBurstUsedThisCombat
			&& TransformationTracker.IsActive(LeviathanSuit.ID, player))
		{
			state.LeviathanBurstUsedThisCombat = true;
			List<Creature> enemies = combatState.HittableEnemies.Where(e => e.IsAlive).ToList();
			if (enemies.Count > 0)
			{
				RelicPresentationHelper.PlayGiantBookOverlay(AudioClipIds.VFX_GIANTBOOK_BLACKHEART);
				RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.SFX_SATANIC_BIBLE, 0.68f);
				await DealBonusDamageAsync(choiceContext, enemies, 18m, ValueProp.Unpowered | ValueProp.Unblockable, player.Creature);
				foreach (Creature enemy in enemies)
				{
					if (enemy.IsAlive)
					{
						await PowerCmd.Apply<VulnerablePower>(choiceContext, enemy, 2m, player.Creature, null);
					}
				}
			}
		}

		// 7. Spider Baby: When hit by an enemy attack, retaliate 8 dmg + 3 Poison + 1 Weak (max 2/turn)
		if (dealer != null
			&& dealer.Side == CombatSide.Enemy
			&& dealer.IsAlive
			&& props.HasFlag(ValueProp.Move)
			&& (result.TotalDamage > 0 || result.BlockedDamage > 0)
			&& state.SpiderRetaliationsThisTurn < 2
			&& TransformationTracker.IsActive(SpiderBabySuit.ID, player))
		{
			state.SpiderRetaliationsThisTurn++;
			await DealBonusDamageAsync(choiceContext, [dealer], 8m, ValueProp.Unpowered, player.Creature);
			if (dealer.IsAlive)
			{
				await PowerCmd.Apply<PoisonPower>(choiceContext, dealer, 3m, player.Creature, null);
				await PowerCmd.Apply<WeakPower>(choiceContext, dealer, 1m, player.Creature, null);
			}
		}
	}

	public static async Task OnEnemyKilledAsync(Player player, ICombatState? combatState)
	{
		if (combatState == null || !CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		// 6. Beelzebub: Spawn 1 Blue Fly when an enemy dies (capped at 3/turn to prevent loop overflow)
		if (TransformationTracker.IsActive(BeelzebubSuit.ID, player))
		{
			PlayerCombatSuitState state = GetState(player);
			if (state.BeelzebubKillFliesThisTurn < 3)
			{
				state.BeelzebubKillFliesThisTurn++;
				await SpawnBlueFliesAsync(player, 1);
			}
		}
	}

	public static async Task OnCurrentHpChangedAsync(Player player, decimal delta)
	{
		if (delta <= 0m || !CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		await TryGrantSeraphimHealingBlockAsync(player);
	}

	public static int OnBeforeGainSoulHeart(Player player, int amount)
	{
		if (amount > 0 && CombatManager.Instance.IsInProgress && !player.Creature.IsDead)
		{
			TaskHelper.RunSafely(TryGrantSeraphimHealingBlockAsync(player));
		}
		return amount;
	}

	private static async Task TryGrantSeraphimHealingBlockAsync(Player player)
	{
		if (!TransformationTracker.IsActive(SeraphimSuit.ID, player))
		{
			return;
		}

		PlayerCombatSuitState state = GetState(player);
		if (state.SeraphimBlockGrantedThisTurn)
		{
			return;
		}

		state.SeraphimBlockGrantedThisTurn = true;
		await CreatureCmd.GainBlock(player.Creature, 4m, ValueProp.Unpowered, null);
	}

	public static async Task OnCombatVictoryAsync(Player player, CombatRoom room)
	{
		if (player.Creature.IsDead)
		{
			return;
		}

		// 8. Fun Guy: Heal 5 HP after combat victory
		if (TransformationTracker.IsActive(FunGuySuit.ID, player))
		{
			await CreatureCmd.Heal(player.Creature, 5m);
		}

		// 9. Super Bum: +25 Gold after combat victory
		if (TransformationTracker.IsActive(SuperBumSuit.ID, player))
		{
			await PlayerCmd.GainGold(25m, player);
		}
	}

	public static Task OnCombatEndAsync(Player player)
	{
		CombatStates.Remove(player.NetId);
		return Task.CompletedTask;
	}

	public static async Task OnItemPurchasedAsync(Player player, MerchantEntry itemPurchased, int goldSpent)
	{
		if (goldSpent <= 0 || player.Creature.IsDead)
		{
			return;
		}

		// 9. Super Bum: Heal 4 HP whenever spending Gold in a shop
		if (TransformationTracker.IsActive(SuperBumSuit.ID, player))
		{
			await CreatureCmd.Heal(player.Creature, 4m);
		}
	}

	public static async Task OnPotionUsedAsync(Player player, PotionModel potion)
	{
		if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		// 11. Spun: Using any potion/consumable in combat grants +1 Strength
		if (TransformationTracker.IsActive(SpunSuit.ID, player))
		{
			await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), player.Creature, 1m, player.Creature, null);
		}
	}

	public static decimal ModifyDamageMultiplicative(
		Player player,
		Creature? target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		// 10. Bob: +25% damage to Poisoned enemies from Attacks or Bombs
		if (target != null
			&& target.Side == CombatSide.Enemy
			&& target.HasPower<PoisonPower>()
			&& dealer == player.Creature
			&& (cardSource?.Type == CardType.Attack || props.HasFlag(ValueProp.Unpowered))
			&& TransformationTracker.IsActive(BobSuit.ID, player))
		{
			return 1.25m;
		}

		return 1m;
	}

	public static decimal ModifyHpLostAfterOsty(
		Player player,
		Creature target,
		decimal amount,
		ValueProp props,
		Creature? dealer,
		CardModel? cardSource)
	{
		// 10. Bob: Halve self-inflicted HP loss from cards/relics (min -1 reduction)
		if (amount > 0m
			&& target == player.Creature
			&& (dealer == null || dealer == player.Creature)
			&& TransformationTracker.IsActive(BobSuit.ID, player))
		{
			decimal reduced = Math.Min(amount - 1m, Math.Floor(amount * 0.5m));
			return Math.Max(0m, reduced);
		}

		return amount;
	}

	// =========================================================================
	// Helpers
	// =========================================================================

	private static int CountFamiliarRelics(Player player)
	{
		if (player?.Relics == null)
		{
			return 0;
		}

		int count = 0;
		foreach (RelicModel relic in player.Relics)
		{
			if (relic is FamiliarShooterRelic or FamiliarTankRelic or Relics.RottenBaby or BloodPuppy or Relics.GuppysHairball or Relics.PunchingBag
				or Incubus or TwistedPair or Succubus or DarkBum or BumFriend or KeyBum or Bumbo or LilBrimstone or LilAbaddon
				or LilMonstro or LilHaunt or LilLoki or LilGurdy or LilDelirium or LilDumpy or LilSpewer or LilPortal or LilChest
				or LittleChad or LittleChubby or LittleGish or Seraphim or GuardianAngel or SwornProtector or CubeOfMeat or BallOfBandages
				or SacrificialDagger or PsyFly or BotFly or SmartFly or AngryFly or PapaFly or HaloOfFlies or DistantAdmiration
				or ForeverAlone or BigFan or FriendZone or ObsessedFan or BestBud or BBF or BlueBabysOnlyFriend or DaddyLonglegs
				or SissyLonglegs or JuicySack or FruityPlum or ChargedBaby or CubeBaby or BuddyInABox or KingBaby or AcidBaby)
			{
				count++;
			}
		}
		return count;
	}

	private static async Task SpawnBlueFliesAsync(Player player, int count)
	{
		if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead)
		{
			return;
		}

		for (int i = 0; i < count; i++)
		{
			if (!CombatManager.Instance.IsInProgress || player.Creature.IsDead)
			{
				break;
			}

			Creature? flyPet = await PlayerCmd.AddPet<Fly>(player);
			if (flyPet?.Monster != null)
			{
				await flyPet.Monster.AfterAddedToRoom();
			}
		}
	}

	private static async Task DealBonusDamageAsync(
		PlayerChoiceContext choiceContext,
		IEnumerable<Creature> targets,
		decimal amount,
		ValueProp props,
		Creature dealer)
	{
		bool prev = _isSuitBonusDamage;
		_isSuitBonusDamage = true;
		try
		{
			foreach (Creature target in targets)
			{
				if (target.IsAlive && CombatManager.Instance.IsInProgress)
				{
					await CreatureCmd.Damage(choiceContext, target, amount, props, dealer, null, null);
				}
			}
		}
		finally
		{
			_isSuitBonusDamage = prev;
		}
	}
}
