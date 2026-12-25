using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Saves.Runs;
using BindingOfTheSpire.Powers;

namespace BindingOfTheSpire.Relics;

public class ChampionBelt : RelicModel
{
	private const int BaseStrength = 2;
	private const int KillsPerPermanentStrength = 3;
	private const int MaxBonusStrength = 4;
	private const int ChampionSpawnChancePercent = 65;

	private int _championsSlain;
	private int _pendingPostCombatHeal;

	public override RelicRarity Rarity => RelicRarity.Shop;

	public override bool ShowCounter => true;

	public override int DisplayAmount => _championsSlain;

	[SavedProperty]
	public int ChampionsSlain
	{
		get => _championsSlain;
		set
		{
			AssertMutable();
			_championsSlain = Math.Max(0, value);
			InvokeDisplayAmountChanged();
		}
	}

	protected override IEnumerable<DynamicVar> CanonicalVars =>
	[
		new PowerVar<StrengthPower>(BaseStrength),
		new IntVar("SpawnChance", ChampionSpawnChancePercent),
		new IntVar("KillsPerStrength", KillsPerPermanentStrength),
		new IntVar("MaxBonusStrength", MaxBonusStrength),
		new GoldVar(ChampionEnemyPower.GoldBountyAmount),
		new HealVar(ChampionEnemyPower.RedHealBountyAmount)
	];

	protected override IEnumerable<IHoverTip> ExtraHoverTips =>
	[
		HoverTipFactory.FromPower<StrengthPower>(),
		HoverTipFactory.FromPower<ChampionEnemyPower>()
	];

	public override async Task BeforeCombatStart()
	{
		_pendingPostCombatHeal = 0;

		int permanentBonus = Math.Min(MaxBonusStrength, _championsSlain / KillsPerPermanentStrength);
		int totalStrength = BaseStrength + permanentBonus;

		Flash([Owner.Creature]);
		await PowerCmd.Apply<StrengthPower>(
			new ThrowingPlayerChoiceContext(),
			Owner.Creature,
			totalStrength,
			Owner.Creature,
			null);

		await TryEmpowerChampionsAsync();
	}

	public override async Task AfterCombatVictory(CombatRoom room)
	{
		if (_pendingPostCombatHeal > 0 && Owner?.Creature != null && Owner.Creature.IsAlive)
		{
			int healAmount = _pendingPostCombatHeal;
			_pendingPostCombatHeal = 0;
			Flash([Owner.Creature]);
			await CreatureCmd.Heal(Owner.Creature, healAmount);
		}
	}

	public override Task AfterCombatEnd(CombatRoom room)
	{
		_pendingPostCombatHeal = 0;
		return Task.CompletedTask;
	}

	internal void RecordChampionSlain()
	{
		int prevBonus = Math.Min(MaxBonusStrength, _championsSlain / KillsPerPermanentStrength);
		_championsSlain++;
		InvokeDisplayAmountChanged();
		int newBonus = Math.Min(MaxBonusStrength, _championsSlain / KillsPerPermanentStrength);
		if (newBonus > prevBonus)
		{
			Flash();
		}
	}

	internal void QueuePostCombatHeal(int amount)
	{
		if (amount > 0)
		{
			_pendingPostCombatHeal += amount;
		}
	}

	private async Task TryEmpowerChampionsAsync()
	{
		if (Owner?.RunState == null
			|| Owner.Creature.CombatState == null
			|| Owner.RunState.CurrentRoom is not CombatRoom { RoomType: RoomType.Monster })
		{
			return;
		}

		// In multiplayer, only the first Champion Belt holder rolls champion spawns for the room.
		Player? designatedRoller = Owner.RunState.Players
			.FirstOrDefault(player => player.Relics.Any(relic => relic is ChampionBelt));
		if (designatedRoller != Owner)
		{
			return;
		}

		List<Creature> candidates = Owner.Creature.CombatState.HittableEnemies
			.Where(enemy => enemy.IsAlive && !enemy.HasPower<ChampionEnemyPower>())
			.ToList();
		if (candidates.Count == 0)
		{
			return;
		}

		Rng rng = new(
			Owner.RunState.Rng.Seed + (ulong)(Owner.RunState.TotalFloor * 13243 + 77),
			"champion_belt_spawn");
		if (rng.NextInt(0, 100) >= ChampionSpawnChancePercent)
		{
			return;
		}

		int championCount = candidates.Count >= 2 ? rng.NextInt(1, 3) : 1;
		var choiceContext = new ThrowingPlayerChoiceContext();

		for (int i = 0; i < championCount && candidates.Count > 0; i++)
		{
			int pickIndex = rng.NextInt(0, candidates.Count);
			Creature target = candidates[pickIndex];
			candidates.RemoveAt(pickIndex);

			ChampionVariant variant = (ChampionVariant)rng.NextInt(0, 3);
			int bonusHp = Math.Max(1, (int)Math.Round(target.MaxHp * 0.30));
			await CreatureCmd.GainMaxHp(target, bonusHp);
			await PowerCmd.Apply<StrengthPower>(choiceContext, target, 2m, target, null);

			ChampionEnemyPower championPower = (ChampionEnemyPower)ModelDb.Power<ChampionEnemyPower>().ToMutable();
			championPower.Variant = variant;
			await PowerCmd.Apply(choiceContext, championPower, target, 1m, Owner.Creature, null);
		}
	}
}
