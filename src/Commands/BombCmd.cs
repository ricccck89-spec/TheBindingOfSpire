using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BindingOfTheSpire.Consumables;
using BindingOfTheSpire.Powers;
using BindingOfTheSpire.Relics;
using BindingOfTheSpire.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.ValueProps;

namespace BindingOfTheSpire.Commands;

/// <summary>
/// Balanced Isaac Bomb system with full Repentance bomb modifier synergy engine.
/// Starting bombs = 0. Damage scales with Act index (12 / 20 / 28).
/// </summary>
public static class BombCmd
{
	public const int StartingBombs = 0;
	public const int MaxBombs = 99;
	public const int PyromaniacHeal = 4;
	public const int BloodBombHpCost = 4;

	public static event Action<Player, bool>? BombsChanged;

	private static Dictionary<ulong, int> Store
	{
		get
		{
			IsaacPlugin.modSave.Bombs ??= new Dictionary<ulong, int>();
			return IsaacPlugin.modSave.Bombs;
		}
	}

	public static int GetBombs(Player player)
	{
		if (player == null)
		{
			return 0;
		}
		if (!Store.TryGetValue(player.NetId, out int count))
		{
			count = StartingBombs;
			Store[player.NetId] = count;
		}
		return count;
	}

	public static void SetBombs(Player player, int amount, bool playFeedback = false)
	{
		if (player == null)
		{
			return;
		}
		int clamped = Math.Clamp(amount, 0, MaxBombs);
		Store[player.NetId] = clamped;
		BombsChanged?.Invoke(player, playFeedback);
	}

	public static void AddBombs(Player player, int delta, bool playFeedback = true, bool applyBogo = true)
	{
		if (player == null || delta == 0)
		{
			return;
		}
		int effectiveDelta = delta;
		if (applyBogo && delta > 0 && player.Relics.Any(r => r is BogoBombs))
		{
			effectiveDelta = delta * 2;
		}
		int next = GetBombs(player) + effectiveDelta;
		SetBombs(player, next, playFeedback);
		Log.Info($"[IsaacPlugin.Bombs] Player {player.NetId} bombs: {GetBombs(player)} (delta {effectiveDelta}, raw {delta}).");
	}

	public static int GetBombDamage(Player player)
	{
		int actIndex = Math.Max(0, player?.RunState?.CurrentActIndex ?? 0);
		int baseDmg = 12 + actIndex * 8; // Act 1: 12, Act 2: 20, Act 3: 28
		if (player == null)
		{
			return baseDmg;
		}
		BombVisualHelper.BombModifiers m = BombVisualHelper.GetAllModifiers(player);
		return (int)ComputeBlastDamage(baseDmg, m, isCardSource: false);
	}

	/// <summary>
	/// Returns effective bomb modifiers for a blast, deterministically activating Nancy Bombs' 2 random bonus effects when owned.
	/// </summary>
	public static BombVisualHelper.BombModifiers ResolveEffectiveModifiers(Player? player, bool forceBlood = false)
	{
		BombVisualHelper.BombModifiers mods = BombVisualHelper.GetAllModifiers(player);
		if (forceBlood)
		{
			mods.Blood = true;
		}
		if (mods.Nancy && player != null)
		{
			ApplyNancyRandomModifiers(ref mods, player);
		}
		return mods;
	}

	/// <summary>
	/// Unified damage calculation for placed bombs, Dr. Fetus cards, and bomb relics so all passive bomb upgrades stack consistently.
	/// </summary>
	public static decimal ComputeBlastDamage(decimal baseDamage, BombVisualHelper.BombModifiers mods, bool isCardSource = false)
	{
		decimal dmg = baseDamage;
		if (isCardSource)
		{
			if (mods.Pyro) dmg += 4m;
			if (mods.Fast) dmg += 4m;
			if (mods.BomberBoy) dmg += 4m;
			if (mods.Rocket) dmg += 6m;
			if (mods.MrMega) dmg = Math.Round(dmg * 1.4m);
		}
		else
		{
			if (mods.Fast) dmg += 6m;
			if (mods.BomberBoy) dmg += 8m;
			if (mods.Rocket) dmg += 12m;
			if (mods.MrMega) dmg = Math.Round(dmg * 1.5m);
		}
		return dmg;
	}

	public static void ResetForNewRun(IRunState? runState)
	{
		Store.Clear();
		if (runState == null)
		{
			return;
		}
		foreach (Player player in runState.Players)
		{
			Store[player.NetId] = StartingBombs;
			BombsChanged?.Invoke(player, false);
		}
	}

	public static bool CanUseBloodBomb(Player? player)
	{
		if (player == null || player.Creature == null || !player.Creature.IsAlive)
		{
			return false;
		}
		return player.Relics.Any(r => r is BloodBombs) && player.Creature.CurrentHp > BloodBombHpCost;
	}

	public static bool CanUseBomb(Player? player)
	{
		if (player == null || !CombatManager.Instance.IsInProgress)
		{
			return false;
		}
		ActionQueueSynchronizer? sync = RunManager.Instance?.ActionQueueSynchronizer;
		if (sync != null && sync.CombatState != ActionSynchronizerCombatState.PlayPhase)
		{
			return false;
		}
		if (GetBombs(player) <= 0 && !CanUseBloodBomb(player))
		{
			return false;
		}
		return player.Creature?.CombatState?.HittableEnemies.Any(e => e.IsAlive) == true;
	}

	/// <summary>
	/// Protects self-blast damage if player holds Host Hat or Pyromaniac.
	/// </summary>
	public static async Task<bool> TryNegateExplosionSelfDamageAsync(Player? player, int healAmount = PyromaniacHeal)
	{
		if (player?.Creature == null || !player.Creature.IsAlive)
		{
			return false;
		}
		if (player.Relics.Any(r => r is Pyromaniac))
		{
			await CreatureCmd.Heal(player.Creature, healAmount);
			return true;
		}
		if (player.Relics.Any(r => r is HostHat))
		{
			await CreatureCmd.GainBlock(player.Creature, 4m, ValueProp.Unpowered, null);
			return true;
		}
		return false;
	}

	public static async Task<bool> UseBombAsync(Player player, PlayerChoiceContext? choiceContext = null)
	{
		if (!CanUseBomb(player))
		{
			return false;
		}

		List<Creature> enemies = player.Creature?.CombatState?.HittableEnemies.Where(e => e.IsAlive).ToList() ?? new List<Creature>();
		if (enemies.Count == 0)
		{
			return false;
		}

		choiceContext ??= new BlockingPlayerChoiceContext();
		bool spentBlood = false;
		if (GetBombs(player) > 0)
		{
			SetBombs(player, GetBombs(player) - 1, playFeedback: true);
		}
		else if (CanUseBloodBomb(player))
		{
			spentBlood = true;
			await CreatureCmd.Damage(choiceContext, player.Creature!, BloodBombHpCost, ValueProp.Unpowered | ValueProp.Unblockable, null);
		}
		else
		{
			return false;
		}

		BombVisualHelper.BombModifiers mods = ResolveEffectiveModifiers(player, forceBlood: spentBlood);

		int damage = (int)ComputeBlastDamage(12 + Math.Max(0, player.RunState?.CurrentActIndex ?? 0) * 8, mods, isCardSource: false);
		await IsaacAttackVfx.PlayIsaacPlacedBombAsync(player.Creature, enemies, mods);

		foreach (Creature enemy in enemies)
		{
			if (!enemy.IsAlive)
			{
				continue;
			}
			await CreatureCmd.Damage(choiceContext, enemy, damage, ValueProp.Unpowered, null);
		}

		await ApplyBombModifiersAfterBlastAsync(player, choiceContext, enemies, mods);

		if (CombatManager.Instance.IsInProgress)
		{
			await CombatManager.Instance.CheckWinCondition();
		}

		return true;
	}

	private static void ApplyNancyRandomModifiers(ref BombVisualHelper.BombModifiers mods, Player player)
	{
		// Deterministic RNG for multiplayer sync; unbiased selection of 2 distinct slots out of 10
		int pickA;
		int pickB;
		if (player.RunState?.Rng?.TreasureRoomRelics != null)
		{
			pickA = player.RunState.Rng.TreasureRoomRelics.NextInt(10);
			pickB = (pickA + 1 + player.RunState.Rng.TreasureRoomRelics.NextInt(9)) % 10;
		}
		else
		{
			pickA = EmbeddedAssetHelper.NextVisualInt(10);
			pickB = (pickA + 1 + EmbeddedAssetHelper.NextVisualInt(9)) % 10;
		}
		ActivateNancySlot(ref mods, pickA);
		ActivateNancySlot(ref mods, pickB);
	}

	private static void ActivateNancySlot(ref BombVisualHelper.BombModifiers mods, int slot)
	{
		switch (slot)
		{
			case 0: mods.Hot = true; break;
			case 1: mods.BobsCurse = true; break;
			case 2: mods.Sad = true; break;
			case 3: mods.Butt = true; break;
			case 4: mods.Bobby = true; break;
			case 5: mods.Scatter = true; break;
			case 6: mods.Sticky = true; break;
			case 7: mods.Brimstone = true; break;
			case 8: mods.Ghost = true; break;
			case 9: mods.Glitter = true; break;
		}
	}

	/// <summary>
	/// Shared synergy resolver invoked by placed bombs, Dr. Fetus cards, and bomb relics.
	/// </summary>
	public static async Task ApplyBombModifiersAfterBlastAsync(
		Player player,
		PlayerChoiceContext choiceContext,
		IReadOnlyList<Creature> enemies,
		BombVisualHelper.BombModifiers mods,
		bool isCardSource = false,
		bool suppressButtSfx = false)
	{
		if (player?.Creature == null)
		{
			return;
		}

		List<Creature> alive = enemies.Where(e => e.IsAlive).ToList();

		if (mods.Hot)
		{
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await PowerCmd.Apply<BurnPower>(choiceContext, e, 3m, player.Creature, null);
			}
		}

		if (mods.BobsCurse)
		{
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await PowerCmd.Apply<PoisonPower>(choiceContext, e, 5m, player.Creature, null);
			}
		}

		if (mods.Butt && alive.Count > 0)
		{
			await IsaacAttackVfx.PlayButtBombFartAsync(alive[0], alive, playSfx: !suppressButtSfx);
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await PowerCmd.Apply<WeakPower>(choiceContext, e, 2m, player.Creature, null);
				await PowerCmd.Apply<VulnerablePower>(choiceContext, e, 2m, player.Creature, null);
			}
		}

		if (mods.Bobby && alive.Count > 0)
		{
			Creature target = alive.OrderBy(e => e.CurrentHp).First();
			if (target.IsAlive)
			{
				await CreatureCmd.Damage(choiceContext, target, isCardSource ? 6m : 8m, ValueProp.Unpowered, null);
			}
		}

		if (mods.Sad && alive.Count > 0)
		{
			await IsaacAttackVfx.PlaySadBombTearsAsync(alive[0], alive, isBlood: mods.Blood);
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await CreatureCmd.Damage(choiceContext, e, isCardSource ? 4m : 6m, ValueProp.Unpowered, null);
			}
		}

		if (mods.Sticky && alive.Count > 0)
		{
			Creature target = alive.OrderByDescending(e => e.CurrentHp).First();
			if (target.IsAlive)
			{
				await PowerCmd.Apply<WeakPower>(choiceContext, target, 2m, player.Creature, null);
				await CreatureCmd.Damage(choiceContext, target, isCardSource ? 4m : 6m, ValueProp.Unpowered, null);
			}
		}

		if (mods.Scatter && alive.Count > 0)
		{
			await IsaacAttackVfx.PlayScatterMiniBombsAsync(alive[0], alive, mods);
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await CreatureCmd.Damage(choiceContext, e, isCardSource ? 4m : 6m, ValueProp.Unpowered, null);
			}
		}

		if (mods.Brimstone && alive.Count > 0)
		{
			await IsaacAttackVfx.PlayBrimstoneBombCrossAsync(alive[0], alive, isMega: mods.MrMega);
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await CreatureCmd.Damage(choiceContext, e, isCardSource ? 6m : 10m, ValueProp.Unpowered, null);
			}
		}

		if (mods.Ghost && alive.Count > 0)
		{
			await IsaacAttackVfx.PlayGhostBombHauntAsync(alive[0], alive);
			foreach (Creature e in alive.Where(x => x.IsAlive))
			{
				await CreatureCmd.Damage(choiceContext, e, isCardSource ? 4m : 6m, ValueProp.Unpowered, null);
				if (e.IsAlive)
				{
					await PowerCmd.Apply<WeakPower>(choiceContext, e, 2m, player.Creature, null);
				}
			}
		}

		if (mods.Blood && player.Creature.IsAlive)
		{
			await CreatureCmd.Heal(player.Creature, isCardSource ? 2 : 3);
		}

		if (!isCardSource && mods.Pyromaniac && player.Creature.IsAlive)
		{
			await CreatureCmd.Heal(player.Creature, PyromaniacHeal);
		}

		if (mods.Glitter && player.Creature != null)
		{
			await TriggerGlitterRewardAsync(player);
		}
	}

	private static async Task TriggerGlitterRewardAsync(Player player)
	{
		int roll = player.RunState.Rng.TreasureRoomRelics.NextInt(100);
		if (roll < 50)
		{
			IsaacAttackVfx.PlayCoinShower(player.Creature, 4);
			await PlayerCmd.GainGold(12m, player);
		}
		else if (roll < 80)
		{
			RelicPresentationHelper.PlayEmbeddedSfx(AudioClipIds.RELIC_HOLY, 0.55f);
			await SoulShieldCommand.GainSoulHeart(player, 3);
		}
		else
		{
			List<ConsumableDefinition> pool = ConsumableRegistry.All
				.Where(d => d.Category == ConsumableCategory.Tarot || d.Category == ConsumableCategory.Pill)
				.ToList();
			if (pool.Count > 0)
			{
				ConsumableDefinition picked = pool[player.RunState.Rng.TreasureRoomRelics.NextInt(pool.Count)];
				if (ModelDb.GetById<PotionModel>(ModelDb.GetId(picked.ModelType)).ToMutable() is IsaacConsumable mut)
				{
					await ConsumableManager.TryGrantConsumableAsync(player, mut);
				}
			}
			else
			{
				await PlayerCmd.GainGold(12m, player);
			}
		}
	}

	public static void ResetListeners()
	{
		BombsChanged = null;
	}
}
